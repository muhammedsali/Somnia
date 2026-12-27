using System.IO;
using SomniaWPF.Somnia.Contracts;
using SomniaWPF.Somnia.Data;
using SomniaWPF.Somnia.Data.Entities;
using SomniaWPF.Somnia.Services;
using SomniaWPF.Somnia.ViewModels;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Somnia.Tests.Somnia;

public sealed class NotesServiceTests
{
    [Fact]
    public async Task GetWorkspaceAsync_CreatesNeutralGeneralFolderWhenNoFoldersExist()
    {
        using DatabaseWorkspace workspace = new();

        NotesWorkspace result = await workspace.CreateService().GetWorkspaceAsync();

        Assert.Equal("Genel", Assert.Single(result.Folders).Name);
        using SomniaDbContext context = workspace.CreateFactory().CreateDbContext();
        Assert.Empty(await context.Notes.ToListAsync());
    }

    [Fact]
    public async Task CreateFolderAsync_PersistsFolderAfterReopen()
    {
        using DatabaseWorkspace workspace = new();
        NotesService service = workspace.CreateService();

        await service.CreateFolderAsync(new NoteFolderDraft { Name = "Personal", DisplayOrder = 3 });

        using SomniaDbContext context = workspace.CreateFactory().CreateDbContext();
        NoteFolderEntity folder = await context.NoteFolders.SingleAsync();
        Assert.Equal("Personal", folder.Name);
        Assert.Equal(3, folder.DisplayOrder);
    }

    [Fact]
    public async Task CreateNoteAsync_PersistsTextNoteAndFolder()
    {
        using DatabaseWorkspace workspace = new();
        NotesService service = workspace.CreateService();
        Guid folderId = await service.CreateFolderAsync(new NoteFolderDraft { Name = "Personal" });

        Guid noteId = await service.CreateNoteAsync(new NoteDraft
        {
            FolderId = folderId,
            Title = "A thought",
            Content = "Keep this locally.",
            Tag = "Ideas",
            Color = "#FFF2CC"
        });

        using SomniaDbContext context = workspace.CreateFactory().CreateDbContext();
        NoteEntity note = await context.Notes.Include(item => item.Folder).SingleAsync();
        Assert.Equal("A thought", note.Title);
        Assert.Equal("Keep this locally.", note.Content);
        Assert.Equal("Ideas", note.Tag);
        Assert.Equal("#FFF2CC", note.Color);
        Assert.Equal("Personal", note.Folder.Name);
        Assert.NotEqual(folderId, noteId);
    }

    [Fact]
    public async Task CreateNoteAsync_PersistsOrderedChecklistRows()
    {
        using DatabaseWorkspace workspace = new();
        NotesService service = workspace.CreateService();
        Guid folderId = await service.CreateFolderAsync(new NoteFolderDraft { Name = "Tasks" });

        await service.CreateNoteAsync(new NoteDraft
        {
            FolderId = folderId,
            Title = "Checklist",
            ChecklistItems =
            [
                new NoteChecklistItemDraft { Text = "Second", DisplayOrder = 1, IsChecked = true },
                new NoteChecklistItemDraft { Text = "First", DisplayOrder = 0 }
            ]
        });

        using SomniaDbContext context = workspace.CreateFactory().CreateDbContext();
        List<NoteChecklistItemEntity> items = await context.NoteChecklistItems
            .OrderBy(item => item.DisplayOrder)
            .ToListAsync();
        Assert.Equal(["First", "Second"], items.Select(item => item.Text));
        Assert.False(items[0].IsChecked);
        Assert.True(items[1].IsChecked);
    }

    [Fact]
    public async Task UpdateMetadataAsync_PersistsPinColorAndArchive()
    {
        using DatabaseWorkspace workspace = new();
        NotesService service = workspace.CreateService();
        Guid noteId = await service.CreateNoteAsync(new NoteDraft { Title = "Metadata" });

        await service.UpdateMetadataAsync(noteId, new NoteMetadataUpdate
        {
            IsPinned = true,
            IsArchived = true,
            Color = "#D9EAD3"
        });

        using SomniaDbContext context = workspace.CreateFactory().CreateDbContext();
        NoteEntity note = await context.Notes.SingleAsync();
        Assert.True(note.IsPinned);
        Assert.True(note.IsArchived);
        Assert.Equal("#D9EAD3", note.Color);
    }

    [Fact]
    public async Task UpdateNoteAsync_ChangesContentAfterReopen()
    {
        using DatabaseWorkspace workspace = new();
        NotesService service = workspace.CreateService();
        Guid noteId = await service.CreateNoteAsync(new NoteDraft { Title = "Before", Content = "Old text" });

        await service.UpdateNoteAsync(noteId, new NoteDraft { Title = "After", Content = "New text" });

        using SomniaDbContext context = workspace.CreateFactory().CreateDbContext();
        NoteEntity note = await context.Notes.SingleAsync();
        Assert.Equal("After", note.Title);
        Assert.Equal("New text", note.Content);
    }

    [Fact]
    public async Task DeleteNoteAsync_RemovesNoteAndChecklistRows()
    {
        using DatabaseWorkspace workspace = new();
        NotesService service = workspace.CreateService();
        Guid noteId = await service.CreateNoteAsync(new NoteDraft
        {
            Title = "Remove me",
            ChecklistItems = [new NoteChecklistItemDraft { Text = "Child" }]
        });

        await service.DeleteNoteAsync(noteId);

        using SomniaDbContext context = workspace.CreateFactory().CreateDbContext();
        Assert.Empty(await context.Notes.ToListAsync());
        Assert.Empty(await context.NoteChecklistItems.ToListAsync());
    }

    [Fact]
    public async Task FolderManagement_RenamesAndSafelyDeletesMovingNotesToFallback()
    {
        using DatabaseWorkspace workspace = new();
        NotesService service = workspace.CreateService();
        Guid generalId = await service.CreateFolderAsync(new NoteFolderDraft { Name = "Genel", DisplayOrder = 0 });
        Guid projectId = await service.CreateFolderAsync(new NoteFolderDraft { Name = "Projeler", DisplayOrder = 1 });

        await service.RenameFolderAsync(projectId, "Yazılım");
        Guid noteId = await service.CreateNoteAsync(new NoteDraft
        {
            FolderId = projectId,
            Title = "Mimari",
            Content = "SOLID tasarım"
        });

        await service.DeleteFolderAsync(projectId);

        NotesWorkspace afterDelete = await service.GetWorkspaceAsync();
        NoteFolderSummary remainingFolder = Assert.Single(afterDelete.Folders);
        Assert.Equal(generalId, remainingFolder.Id);
        NoteSummary preservedNote = Assert.Single(afterDelete.Notes);
        Assert.Equal(noteId, preservedNote.Id);
        Assert.Equal(generalId, preservedNote.FolderId);

        // Son kalan klasör silinmeye çalışıldığında hata fırlatmalı. // Deleting the last remaining folder must throw.
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.DeleteFolderAsync(generalId));
    }

    [Fact]
    public async Task DuplicateNoteAsync_CopiesContentColorTagAndChecklistItems()
    {
        using DatabaseWorkspace workspace = new();
        NotesService service = workspace.CreateService();
        Guid originalId = await service.CreateNoteAsync(new NoteDraft
        {
            Title = "Alışveriş",
            Tag = "Ev",
            Color = "#10B981",
            IsPinned = true,
            IsChecklist = true,
            ChecklistItems =
            [
                new NoteChecklistItemDraft { Text = "Kahve", IsChecked = false, DisplayOrder = 0 },
                new NoteChecklistItemDraft { Text = "Süt", IsChecked = true, DisplayOrder = 1 }
            ]
        });

        Guid copyId = await service.DuplicateNoteAsync(originalId);

        Assert.NotEqual(originalId, copyId);
        NotesWorkspace loaded = await service.GetWorkspaceAsync();
        Assert.Equal(2, loaded.Notes.Count);
        NoteSummary copy = Assert.Single(loaded.Notes, n => n.Id == copyId);
        Assert.Equal("Alışveriş (Kopya)", copy.Title);
        Assert.Equal("#10B981", copy.Color);
        Assert.Equal("Ev", copy.Tag);
        Assert.False(copy.IsPinned);
        Assert.Equal(2, copy.ChecklistItems.Count);
        Assert.Equal(["Kahve", "Süt"], copy.ChecklistItems.Select(i => i.Text));
    }

    [Fact]
    public async Task NotesViewModel_QuickComposerTagFilterUndoAndColorChangeWorkEndToEnd()
    {
        using DatabaseWorkspace workspace = new();
        NotesService service = workspace.CreateService();
        NotesViewModel vm = new(service);
        await vm.LoadAsync();

        // 1. Hızlı oluşturucu ile metinden kontrol listesine dönüştürüp sabitli not kaydet.
        // 1. Use inline quick composer: convert text lines to checklist, pin, color, and save.
        vm.ExpandQuickComposer();
        vm.QuickTitle = "Sprint Görevleri";
        vm.QuickContent = "Tasarım\nTestler";
        vm.QuickTag = "İş, Önemli";
        vm.SelectQuickColor("#38BDF8");
        vm.ToggleQuickPin();
        vm.ToggleQuickChecklistMode();
        Assert.True(vm.QuickIsChecklist);
        Assert.Equal(2, vm.QuickChecklistItems.Count);

        await vm.SaveQuickNoteAsync();
        Assert.False(vm.IsQuickComposerExpanded);
        Assert.Single(vm.PinnedCards);
        Assert.Empty(vm.OtherCards);
        Assert.Equal(1, vm.PinnedNotesCount);
        Assert.True(vm.HasTagChips);

        // 2. İkinci normal not ekle -> Sabitlenenler ve Diğerleri başlıkları ayrışmalı.
        // 2. Add a second unpinned note -> Pinned & Others sections should split cleanly.
        await vm.CreateNoteAsync(new NoteDraft { Title = "Kitap Listesi", Content = "Suç ve Ceza", Tag = "Kişisel" });
        Assert.True(vm.ShowSectionHeaders);
        Assert.Single(vm.PinnedCards);
        Assert.Single(vm.OtherCards);

        // 3. Etiket çipi ile filtrele ve temizle. // 3. Filter via dynamic tag chip and clear.
        vm.SelectTag("Kişisel");
        Assert.Single(vm.VisibleNotes);
        Assert.Equal("Kitap Listesi", vm.VisibleNotes[0].Title);
        vm.ClearFilters();
        Assert.Equal(2, vm.VisibleNotes.Count);

        // 4. Kart üzerinden renk değiştir ve panoya kopyalama biçimini doğrula.
        // 4. Recolor via quick action and verify clipboard formatting.
        NoteSummary pinnedNote = vm.PinnedCards[0].Note;
        await vm.SetNoteColorAsync(pinnedNote, "#EC4899");
        Assert.Equal("#EC4899", vm.PinnedCards[0].Color);
        string clip = NotesViewModel.FormatNoteForClipboard(vm.PinnedCards[0].Note);
        Assert.Contains("Sprint Görevleri", clip);
        Assert.Contains("[ ] Tasarım", clip);

        // 5. Sil ve Geri Al (Undo) ile eksiksiz geri yükle. // 5. Delete and restore via instant Undo.
        await vm.DeleteNoteAsync(pinnedNote.Id);
        Assert.True(vm.CanUndoDelete);
        Assert.Single(vm.Notes);

        await vm.UndoDeleteAsync();
        Assert.False(vm.CanUndoDelete);
        Assert.Equal(2, vm.Notes.Count);
        NoteSummary restored = Assert.Single(vm.Notes, n => n.Title == "Sprint Görevleri");
        Assert.True(restored.IsPinned);
        Assert.Equal("#EC4899", restored.Color);
        Assert.Equal(2, restored.ChecklistItems.Count);
    }

    private sealed class DatabaseWorkspace : IDisposable
    {
        public DatabaseWorkspace()
        {
            DirectoryPath = Path.Combine(
                Environment.CurrentDirectory,
                ".somnia-test-data",
                Guid.NewGuid().ToString("N"));
            DatabasePath = Path.Combine(DirectoryPath, "somnia.db");
            Directory.CreateDirectory(DirectoryPath);
            using SomniaDbContext context = SomniaDatabase.CreateFactory(DatabasePath).CreateDbContext();
            context.Database.EnsureCreated();
        }

        private string DirectoryPath { get; }

        private string DatabasePath { get; }

        public IDbContextFactory<SomniaDbContext> CreateFactory() =>
            SomniaDatabase.CreateFactory(DatabasePath);

        public NotesService CreateService() => new(CreateFactory());

        public void Dispose()
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            if (Directory.Exists(DirectoryPath))
            {
                Directory.Delete(DirectoryPath, recursive: true);
            }
        }
    }
}
