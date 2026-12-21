using System.IO;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Data;
using FluentFlyoutWPF.Somnia.Data.Entities;
using FluentFlyoutWPF.Somnia.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FluentFlyout.Tests.Somnia;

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
