using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Data;
using FluentFlyoutWPF.Somnia.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace FluentFlyoutWPF.Somnia.Services;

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
        NoteChecklistItemDraft[] drafts = (items ?? []).ToArray();
        if (isChecklist && drafts.Length == 0)
        {
            drafts = [new NoteChecklistItemDraft()];
        }

        return drafts
            .Select(item => new NoteChecklistItemEntity
            {
                Text = item.Text.Trim(),
                IsChecked = item.IsChecked,
                DisplayOrder = item.DisplayOrder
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
