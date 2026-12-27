using SomniaWPF.Somnia.Contracts;
using SomniaWPF.Somnia.Data;
using SomniaWPF.Somnia.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace SomniaWPF.Somnia.Services;

public sealed class NotesService(IDbContextFactory<SomniaDbContext> dbContextFactory)
{
    private const string DefaultFolderName = "Genel";

    public async Task<NotesWorkspace> GetWorkspaceAsync(CancellationToken cancellationToken = default)
    {
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        List<NoteFolderEntity> folders = await context.NoteFolders
            .OrderBy(folder => folder.DisplayOrder)
            .ThenBy(folder => folder.Id)
            .ToListAsync(cancellationToken);

        if (folders.Count == 0)
        {
            NoteFolderEntity defaultFolder = new() { Name = DefaultFolderName, DisplayOrder = 0 };
            context.NoteFolders.Add(defaultFolder);
            await context.SaveChangesAsync(cancellationToken);
            folders.Add(defaultFolder);
        }

        List<NoteEntity> notes = await context.Notes
            .Include(note => note.ChecklistItems)
            .Where(note => !note.IsDeleted)
            .OrderByDescending(note => note.IsPinned)
            .ThenByDescending(note => note.UpdatedAt)
            .ThenBy(note => note.Id)
            .ToListAsync(cancellationToken);

        return new NotesWorkspace(
            folders.Select(folder => new NoteFolderSummary(
                    ToPublicId(folder.Id, PublicIdKind.Folder),
                    folder.Name,
                    folder.DisplayOrder))
                .ToArray(),
            notes.Select(ToSummary).ToArray());
    }

    public async Task<Guid> CreateFolderAsync(
        NoteFolderDraft draft,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ArgumentException.ThrowIfNullOrWhiteSpace(draft.Name);

        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        NoteFolderEntity folder = new()
        {
            Name = draft.Name.Trim(),
            DisplayOrder = draft.DisplayOrder
        };
        context.NoteFolders.Add(folder);
        await context.SaveChangesAsync(cancellationToken);
        return ToPublicId(folder.Id, PublicIdKind.Folder);
    }

    // Mevcut bir not klasörünü yeniden adlandırır. // Renames an existing note folder cleanly.
    public async Task RenameFolderAsync(
        Guid folderId,
        string newName,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(newName);

        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        int id = FromPublicId(folderId, PublicIdKind.Folder);
        NoteFolderEntity folder = await context.NoteFolders
            .SingleOrDefaultAsync(candidate => candidate.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Note folder '{folderId}' was not found.");

        folder.Name = newName.Trim();
        await context.SaveChangesAsync(cancellationToken);
    }

    // Bir klasörü siler ve içindeki notları veri kaybı olmadan varsayılan klasöre taşır.
    // Deletes a folder and safely reassigns its notes to a fallback folder so zero notes are lost.
    public async Task DeleteFolderAsync(
        Guid folderId,
        CancellationToken cancellationToken = default)
    {
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        int id = FromPublicId(folderId, PublicIdKind.Folder);
        List<NoteFolderEntity> allFolders = await context.NoteFolders
            .OrderBy(folder => folder.DisplayOrder)
            .ThenBy(folder => folder.Id)
            .ToListAsync(cancellationToken);

        NoteFolderEntity target = allFolders.SingleOrDefault(folder => folder.Id == id)
            ?? throw new KeyNotFoundException($"Note folder '{folderId}' was not found.");

        if (allFolders.Count <= 1)
        {
            throw new InvalidOperationException("Son kalan klasör silinemez.");
        }

        NoteFolderEntity fallback = allFolders.First(folder => folder.Id != id);
        List<NoteEntity> notesInFolder = await context.Notes
            .Where(note => note.FolderId == id)
            .ToListAsync(cancellationToken);
        foreach (NoteEntity note in notesInFolder)
        {
            note.FolderId = fallback.Id;
        }

        context.NoteFolders.Remove(target);
        await context.SaveChangesAsync(cancellationToken);
    }

    // Mevcut bir notu tüm içeriği, rengi, etiketi ve kontrol listesi maddeleriyle kopyalar.
    // Duplicates an existing note including content, color, tag, and ordered checklist items.
    public async Task<Guid> DuplicateNoteAsync(
        Guid noteId,
        CancellationToken cancellationToken = default)
    {
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        int id = FromPublicId(noteId, PublicIdKind.Note);
        NoteEntity original = await context.Notes
            .Include(candidate => candidate.ChecklistItems)
            .SingleOrDefaultAsync(candidate => candidate.Id == id && !candidate.IsDeleted, cancellationToken)
            ?? throw new KeyNotFoundException($"Note '{noteId}' was not found.");

        DateTime now = DateTime.UtcNow;
        string copyTitle = string.IsNullOrWhiteSpace(original.Title)
            ? "Kopya Not"
            : $"{original.Title} (Kopya)";

        NoteEntity copy = new()
        {
            FolderId = original.FolderId,
            Title = copyTitle,
            Content = original.Content,
            Tag = original.Tag,
            Color = original.Color,
            IsPinned = false,
            IsArchived = original.IsArchived,
            CreatedAt = now,
            UpdatedAt = now,
            ChecklistItems = original.ChecklistItems
                .OrderBy(item => item.DisplayOrder)
                .ThenBy(item => item.Id)
                .Select((item, index) => new NoteChecklistItemEntity
                {
                    Text = item.Text,
                    IsChecked = item.IsChecked,
                    DisplayOrder = index
                })
                .ToList()
        };

        context.Notes.Add(copy);
        await context.SaveChangesAsync(cancellationToken);
        return ToPublicId(copy.Id, PublicIdKind.Note);
    }

    public async Task<Guid> CreateNoteAsync(
        NoteDraft draft,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(draft);
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        NoteFolderEntity folder = await ResolveFolderAsync(context, draft.FolderId, cancellationToken);
        DateTime now = DateTime.UtcNow;
        NoteEntity note = new()
        {
            FolderId = folder.Id,
            Title = draft.Title.Trim(),
            Content = draft.Content,
            Tag = draft.Tag.Trim(),
            Color = draft.Color,
            IsPinned = draft.IsPinned ?? false,
            IsArchived = draft.IsArchived ?? false,
            CreatedAt = now,
            UpdatedAt = now,
            ChecklistItems = CreateChecklistItems(draft.ChecklistItems, draft.IsChecklist)
        };
        context.Notes.Add(note);
        await context.SaveChangesAsync(cancellationToken);
        return ToPublicId(note.Id, PublicIdKind.Note);
    }

    public async Task UpdateNoteAsync(
        Guid noteId,
        NoteDraft draft,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(draft);
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        int id = FromPublicId(noteId, PublicIdKind.Note);
        NoteEntity note = await context.Notes
            .Include(candidate => candidate.ChecklistItems)
            .SingleOrDefaultAsync(candidate => candidate.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Note '{noteId}' was not found.");

        if (draft.FolderId is Guid folderId)
        {
            note.FolderId = (await ResolveFolderAsync(context, folderId, cancellationToken)).Id;
        }

        note.Title = draft.Title.Trim();
        note.Content = draft.Content;
        note.Tag = draft.Tag.Trim();
        note.Color = draft.Color;
        if (draft.IsPinned is bool isPinned)
        {
            note.IsPinned = isPinned;
        }

        if (draft.IsArchived is bool isArchived)
        {
            note.IsArchived = isArchived;
        }

        note.UpdatedAt = DateTime.UtcNow;
        context.NoteChecklistItems.RemoveRange(note.ChecklistItems);
        note.ChecklistItems = CreateChecklistItems(draft.ChecklistItems, draft.IsChecklist);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateMetadataAsync(
        Guid noteId,
        NoteMetadataUpdate update,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(update);
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        NoteEntity note = await FindNoteAsync(context, noteId, cancellationToken);

        if (update.IsPinned is bool isPinned)
        {
            note.IsPinned = isPinned;
        }

        if (update.IsArchived is bool isArchived)
        {
            note.IsArchived = isArchived;
        }

        if (update.Color is not null)
        {
            note.Color = update.Color;
        }

        if (update.Tag is not null)
        {
            note.Tag = update.Tag.Trim();
        }

        if (update.FolderId is Guid folderId)
        {
            note.FolderId = (await ResolveFolderAsync(context, folderId, cancellationToken)).Id;
        }

        note.UpdatedAt = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteNoteAsync(Guid noteId, CancellationToken cancellationToken = default)
    {
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        NoteEntity note = await FindNoteAsync(context, noteId, cancellationToken);
        // Google Drive ile eşitlenmiş notlar senkronizasyonda buluttan silinmek üzere işaretlenir.
        // Notes synced with Google Drive are tombstoned so the next sync deletes the remote file cleanly.
        if (!string.IsNullOrWhiteSpace(note.GoogleDriveFileId))
        {
            note.IsDeleted = true;
            note.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            context.Notes.Remove(note);
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private static async Task<NoteFolderEntity> ResolveFolderAsync(
        SomniaDbContext context,
        Guid? publicFolderId,
        CancellationToken cancellationToken)
    {
        if (publicFolderId is Guid requestedFolderId)
        {
            int folderId = FromPublicId(requestedFolderId, PublicIdKind.Folder);
            return await context.NoteFolders.SingleOrDefaultAsync(folder => folder.Id == folderId, cancellationToken)
                ?? throw new KeyNotFoundException($"Note folder '{requestedFolderId}' was not found.");
        }

        NoteFolderEntity? folder = await context.NoteFolders
            .OrderBy(candidate => candidate.DisplayOrder)
            .ThenBy(candidate => candidate.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (folder is not null)
        {
            return folder;
        }

        folder = new NoteFolderEntity { Name = DefaultFolderName, DisplayOrder = 0 };
        context.NoteFolders.Add(folder);
        await context.SaveChangesAsync(cancellationToken);
        return folder;
    }

    private static async Task<NoteEntity> FindNoteAsync(
        SomniaDbContext context,
        Guid publicNoteId,
        CancellationToken cancellationToken)
    {
        int noteId = FromPublicId(publicNoteId, PublicIdKind.Note);
        return await context.Notes.SingleOrDefaultAsync(note => note.Id == noteId, cancellationToken)
            ?? throw new KeyNotFoundException($"Note '{publicNoteId}' was not found.");
    }

    private static List<NoteChecklistItemEntity> CreateChecklistItems(
        IReadOnlyList<NoteChecklistItemDraft>? items,
        bool isChecklist)
    {
        // Yalnızca dolu kontrol listesi maddelerini kaydet; hayalet boş satır üretme.
        // Persist only non-empty checklist rows to avoid blank phantom checkboxes.
        NoteChecklistItemDraft[] drafts = (items ?? [])
            .Where(item => !string.IsNullOrWhiteSpace(item.Text))
            .ToArray();

        return drafts
            .Select((item, index) => new NoteChecklistItemEntity
            {
                Text = item.Text.Trim(),
                IsChecked = item.IsChecked,
                DisplayOrder = item.DisplayOrder >= 0 ? item.DisplayOrder : index
            })
            .ToList();
    }

    private static NoteSummary ToSummary(NoteEntity note) =>
        new(
            ToPublicId(note.Id, PublicIdKind.Note),
            ToPublicId(note.FolderId, PublicIdKind.Folder),
            note.Title,
            note.Content,
            note.Tag,
            note.Color,
            note.IsPinned,
            note.IsArchived,
            note.CreatedAt,
            note.UpdatedAt,
            note.ChecklistItems
                .OrderBy(item => item.DisplayOrder)
                .ThenBy(item => item.Id)
                .Select(item => new NoteChecklistItemSummary(item.Text, item.IsChecked, item.DisplayOrder))
                .ToArray());

    private static Guid ToPublicId(int id, PublicIdKind kind) =>
        new(id, kind == PublicIdKind.Note ? (short)0x4E54 : (short)0x464F, 0, new byte[8]);

    private static int FromPublicId(Guid id, PublicIdKind kind)
    {
        byte[] bytes = id.ToByteArray();
        byte[] expected = ToPublicId(1, kind).ToByteArray();
        if (id == Guid.Empty || !bytes.Skip(4).SequenceEqual(expected.Skip(4)))
        {
            throw new ArgumentException("The identifier is not a valid Somnia note identifier.", nameof(id));
        }

        int entityId = BitConverter.ToInt32(bytes, 0);
        if (entityId <= 0)
        {
            throw new ArgumentException("The identifier is not a valid Somnia note identifier.", nameof(id));
        }

        return entityId;
    }

    private enum PublicIdKind
    {
        Note,
        Folder
    }
}
