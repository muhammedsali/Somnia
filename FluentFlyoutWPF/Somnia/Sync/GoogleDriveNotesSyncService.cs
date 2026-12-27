using System.IO;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Data;
using FluentFlyoutWPF.Somnia.Data.Entities;
using FluentFlyoutWPF.Somnia.Sync.Gateways;
using Microsoft.EntityFrameworkCore;

namespace FluentFlyoutWPF.Somnia.Sync;

// Notları ve klasörleri Google Drive'daki 'Somnia/Notlar' klasörüyle çift yönlü (Markdown + LWW) eşitler.
// Synchronizes notes and folders bidirectionally with 'Somnia/Notlar' in Google Drive using Markdown + LWW.
public sealed class GoogleDriveNotesSyncService(IDbContextFactory<SomniaDbContext> dbContextFactory)
{
    public async Task<ModuleSyncStats> SyncAsync(
        IGoogleDriveGateway gateway,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(gateway);

        int pushed = 0;
        int pulled = 0;
        int deleted = 0;

        string notesRootFolderId = await gateway.EnsureNotesRootFolderAsync(cancellationToken);
        IReadOnlyList<RemoteDriveNoteFile> remoteFiles =
            await gateway.ListNoteFilesAsync(notesRootFolderId, cancellationToken);
        Dictionary<string, RemoteDriveNoteFile> remoteById = remoteFiles
            .ToDictionary(file => file.Id, StringComparer.Ordinal);

        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        List<NoteFolderEntity> folders = await context.NoteFolders.OrderBy(f => f.DisplayOrder).ToListAsync(cancellationToken);
        List<NoteEntity> localNotes = await context.Notes
            .Include(note => note.Folder)
            .Include(note => note.ChecklistItems)
            .ToListAsync(cancellationToken);

        Dictionary<string, string> driveFolderCache = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> handledRemoteIds = new(StringComparer.Ordinal);

        async Task<string> ResolveDriveFolderIdAsync(NoteFolderEntity folder)
        {
            if (!string.IsNullOrWhiteSpace(folder.GoogleDriveFolderId))
            {
                return folder.GoogleDriveFolderId;
            }

            if (!driveFolderCache.TryGetValue(folder.Name, out string? folderId))
            {
                folderId = await gateway.EnsureSubFolderAsync(notesRootFolderId, folder.Name, cancellationToken);
                driveFolderCache[folder.Name] = folderId;
            }

            folder.GoogleDriveFolderId = folderId;
            return folderId;
        }

        foreach (NoteEntity local in localNotes)
        {
            if (local.IsDeleted)
            {
                if (!string.IsNullOrWhiteSpace(local.GoogleDriveFileId))
                {
                    handledRemoteIds.Add(local.GoogleDriveFileId);
                    if (remoteById.TryGetValue(local.GoogleDriveFileId, out RemoteDriveNoteFile? existingRemote) &&
                        !existingRemote.IsTrashed)
                    {
                        await gateway.DeleteFileAsync(local.GoogleDriveFileId, cancellationToken);
                    }

                    deleted++;
                }

                context.Notes.Remove(local);
                continue;
            }

            string folderName = local.Folder?.Name ?? "Genel";
            if (string.IsNullOrWhiteSpace(local.GoogleDriveFileId))
            {
                string driveFolderId = local.Folder is not null
                    ? await ResolveDriveFolderIdAsync(local.Folder)
                    : await gateway.EnsureSubFolderAsync(notesRootFolderId, folderName, cancellationToken);

                string markdown = NoteMarkdownCodec.Serialize(local, folderName);
                string fileName = NoteMarkdownCodec.BuildSafeFileName(local.Title, local.Id);
                RemoteDriveNoteFile created = await gateway.CreateNoteFileAsync(
                    driveFolderId,
                    fileName,
                    folderName,
                    markdown,
                    cancellationToken);

                local.GoogleDriveFileId = created.Id;
                local.UpdatedAt = DateTime.SpecifyKind(created.ModifiedTimeUtc, DateTimeKind.Utc);
                handledRemoteIds.Add(created.Id);
                pushed++;
                continue;
            }

            handledRemoteIds.Add(local.GoogleDriveFileId);
            if (!remoteById.TryGetValue(local.GoogleDriveFileId, out RemoteDriveNoteFile? remote) || remote.IsTrashed)
            {
                context.Notes.Remove(local);
                deleted++;
                continue;
            }

            DateTime localUpdatedUtc = DateTime.SpecifyKind(local.UpdatedAt, DateTimeKind.Utc);
            DateTime remoteUpdatedUtc = DateTime.SpecifyKind(remote.ModifiedTimeUtc, DateTimeKind.Utc);

            if (localUpdatedUtc > remoteUpdatedUtc.AddSeconds(1))
            {
                string markdown = NoteMarkdownCodec.Serialize(local, folderName);
                string fileName = NoteMarkdownCodec.BuildSafeFileName(local.Title, local.Id);
                RemoteDriveNoteFile updated = await gateway.UpdateNoteFileAsync(
                    local.GoogleDriveFileId,
                    fileName,
                    folderName,
                    markdown,
                    cancellationToken);
                local.UpdatedAt = DateTime.SpecifyKind(updated.ModifiedTimeUtc, DateTimeKind.Utc);
                pushed++;
            }
            else if (remoteUpdatedUtc > localUpdatedUtc.AddSeconds(1))
            {
                ParsedDriveNote parsed = NoteMarkdownCodec.Deserialize(
                    remote.Content,
                    Path.GetFileNameWithoutExtension(remote.FileName),
                    remote.FolderName,
                    remote.ModifiedTimeUtc);
                NoteFolderEntity targetFolder = await EnsureLocalFolderAsync(context, folders, parsed.FolderName, cancellationToken);
                ApplyParsedToLocal(context, parsed, local, targetFolder);
                pulled++;
            }
        }

        // Google Drive'da olup yerelde bulunmayan yeni Markdown notlarını içe aktar.
        // Import remote Drive Markdown notes that do not yet exist locally.
        foreach (RemoteDriveNoteFile remote in remoteFiles)
        {
            if (remote.IsTrashed || handledRemoteIds.Contains(remote.Id))
            {
                continue;
            }

            ParsedDriveNote parsed = NoteMarkdownCodec.Deserialize(
                remote.Content,
                Path.GetFileNameWithoutExtension(remote.FileName),
                remote.FolderName,
                remote.ModifiedTimeUtc);
            NoteFolderEntity targetFolder = await EnsureLocalFolderAsync(context, folders, parsed.FolderName, cancellationToken);

            NoteEntity newNote = new()
            {
                GoogleDriveFileId = remote.Id,
                Folder = targetFolder,
                CreatedAt = parsed.UpdatedAtUtc
            };
            ApplyParsedToLocal(context, parsed, newNote, targetFolder);
            context.Notes.Add(newNote);
            pulled++;
        }

        await context.SaveChangesAsync(cancellationToken);
        return new ModuleSyncStats("Notlar", pushed, pulled, deleted, Succeeded: true);
    }

    private static async Task<NoteFolderEntity> EnsureLocalFolderAsync(
        SomniaDbContext context,
        List<NoteFolderEntity> folders,
        string folderName,
        CancellationToken cancellationToken)
    {
        string normalized = string.IsNullOrWhiteSpace(folderName) ? "Genel" : folderName.Trim();
        NoteFolderEntity? existing = folders.FirstOrDefault(folder =>
            string.Equals(folder.Name, normalized, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            return existing;
        }

        NoteFolderEntity created = new()
        {
            Name = normalized,
            DisplayOrder = folders.Count == 0 ? 0 : folders.Max(folder => folder.DisplayOrder) + 1
        };
        context.NoteFolders.Add(created);
        await context.SaveChangesAsync(cancellationToken);
        folders.Add(created);
        return created;
    }

    private static void ApplyParsedToLocal(
        SomniaDbContext context,
        ParsedDriveNote parsed,
        NoteEntity target,
        NoteFolderEntity folder)
    {
        target.Folder = folder;
        target.FolderId = folder.Id;
        target.Title = parsed.Title;
        target.Content = parsed.Content;
        target.Tag = parsed.Tag;
        target.Color = parsed.Color;
        target.IsPinned = parsed.IsPinned;
        target.IsArchived = parsed.IsArchived;
        target.UpdatedAt = parsed.UpdatedAtUtc;

        if (target.ChecklistItems.Count > 0)
        {
            context.NoteChecklistItems.RemoveRange(target.ChecklistItems);
            target.ChecklistItems.Clear();
        }

        foreach ((string text, bool isChecked, int order) in parsed.ChecklistItems)
        {
            target.ChecklistItems.Add(new NoteChecklistItemEntity
            {
                Text = text,
                IsChecked = isChecked,
                DisplayOrder = order
            });
        }
    }
}
