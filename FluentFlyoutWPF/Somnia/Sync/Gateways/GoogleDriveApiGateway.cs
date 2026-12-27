using System.IO;
using System.Text;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Drive.v3;
using Google.Apis.Services;
using DriveFile = Google.Apis.Drive.v3.Data.File;

namespace FluentFlyoutWPF.Somnia.Sync.Gateways;

// Resmi Google.Apis.Drive.v3 istemcisi ile 'Somnia/Notlar' klasör senkronizasyonu ağ geçidi.
// Live Google Drive API v3 gateway managing Markdown note files under 'Somnia/Notlar'.
public sealed class GoogleDriveApiGateway(UserCredential credential) : IGoogleDriveGateway, IDisposable
{
    private const string FolderMimeType = "application/vnd.google-apps.folder";
    private const string MarkdownMimeType = "text/markdown";

    private readonly DriveService driveService = new(new BaseClientService.Initializer
    {
        HttpClientInitializer = credential,
        ApplicationName = "Somnia"
    });

    public async Task<string> EnsureNotesRootFolderAsync(CancellationToken cancellationToken = default)
    {
        string somniaRootId = await EnsureFolderCoreAsync(parentId: null, "Somnia", cancellationToken);
        return await EnsureFolderCoreAsync(somniaRootId, "Notlar", cancellationToken);
    }

    public Task<string> EnsureSubFolderAsync(
        string parentFolderId,
        string folderName,
        CancellationToken cancellationToken = default) =>
        EnsureFolderCoreAsync(parentFolderId, string.IsNullOrWhiteSpace(folderName) ? "Genel" : folderName.Trim(), cancellationToken);

    public async Task<IReadOnlyList<RemoteDriveNoteFile>> ListNoteFilesAsync(
        string notesRootFolderId,
        CancellationToken cancellationToken = default)
    {
        List<RemoteDriveNoteFile> results = [];

        // Önce 'Somnia/Notlar' altındaki alt klasörleri listeler. // First list subfolders under 'Somnia/Notlar'.
        Dictionary<string, string> folderNamesById = new(StringComparer.Ordinal)
        {
            [notesRootFolderId] = "Genel"
        };

        FilesResource.ListRequest folderQuery = driveService.Files.List();
        folderQuery.Q = $"'{EscapeQuery(notesRootFolderId)}' in parents and mimeType = '{FolderMimeType}' and trashed = false";
        folderQuery.Fields = "files(id, name)";
        var subFolders = await folderQuery.ExecuteAsync(cancellationToken);
        if (subFolders.Files is not null)
        {
            foreach (DriveFile subFolder in subFolders.Files)
            {
                if (!string.IsNullOrWhiteSpace(subFolder.Id))
                {
                    folderNamesById[subFolder.Id] = subFolder.Name ?? "Genel";
                }
            }
        }

        // Her klasördeki Markdown dosyalarını okur. // Reads Markdown note files inside each folder.
        foreach ((string folderId, string folderName) in folderNamesById)
        {
            FilesResource.ListRequest fileQuery = driveService.Files.List();
            fileQuery.Q = $"'{EscapeQuery(folderId)}' in parents and mimeType != '{FolderMimeType}'";
            fileQuery.Fields = "files(id, name, modifiedTime, trashed)";
            var files = await fileQuery.ExecuteAsync(cancellationToken);
            if (files.Files is null)
            {
                continue;
            }

            foreach (DriveFile file in files.Files)
            {
                if (string.IsNullOrWhiteSpace(file.Id))
                {
                    continue;
                }

                bool isTrashed = file.Trashed == true;
                string content = string.Empty;
                if (!isTrashed)
                {
                    using MemoryStream stream = new();
                    await driveService.Files.Get(file.Id).DownloadAsync(stream, cancellationToken);
                    content = Encoding.UTF8.GetString(stream.ToArray());
                }

                DateTime modifiedUtc = file.ModifiedTimeDateTimeOffset?.UtcDateTime ?? DateTime.UtcNow;
                results.Add(new RemoteDriveNoteFile(
                    file.Id,
                    file.Name ?? "Not.md",
                    folderName,
                    content,
                    modifiedUtc,
                    isTrashed));
            }
        }

        return results;
    }

    public async Task<RemoteDriveNoteFile> CreateNoteFileAsync(
        string folderId,
        string fileName,
        string folderName,
        string markdownContent,
        CancellationToken cancellationToken = default)
    {
        DriveFile metadata = new()
        {
            Name = fileName,
            MimeType = MarkdownMimeType,
            Parents = [folderId]
        };

        byte[] bytes = Encoding.UTF8.GetBytes(markdownContent);
        using MemoryStream stream = new(bytes);
        FilesResource.CreateMediaUpload upload = driveService.Files.Create(metadata, stream, MarkdownMimeType);
        upload.Fields = "id, name, modifiedTime";
        await upload.UploadAsync(cancellationToken);

        DriveFile created = upload.ResponseBody
            ?? throw new InvalidOperationException("Google Drive dosya yükleme yanıtı boş döndü.");

        return new RemoteDriveNoteFile(
            created.Id,
            created.Name ?? fileName,
            folderName,
            markdownContent,
            created.ModifiedTimeDateTimeOffset?.UtcDateTime ?? DateTime.UtcNow,
            IsTrashed: false);
    }

    public async Task<RemoteDriveNoteFile> UpdateNoteFileAsync(
        string fileId,
        string fileName,
        string folderName,
        string markdownContent,
        CancellationToken cancellationToken = default)
    {
        DriveFile metadata = new()
        {
            Name = fileName,
            MimeType = MarkdownMimeType
        };

        byte[] bytes = Encoding.UTF8.GetBytes(markdownContent);
        using MemoryStream stream = new(bytes);
        FilesResource.UpdateMediaUpload upload = driveService.Files.Update(metadata, fileId, stream, MarkdownMimeType);
        upload.Fields = "id, name, modifiedTime";
        await upload.UploadAsync(cancellationToken);

        DriveFile updated = upload.ResponseBody
            ?? throw new InvalidOperationException("Google Drive dosya güncelleme yanıtı boş döndü.");

        return new RemoteDriveNoteFile(
            updated.Id ?? fileId,
            updated.Name ?? fileName,
            folderName,
            markdownContent,
            updated.ModifiedTimeDateTimeOffset?.UtcDateTime ?? DateTime.UtcNow,
            IsTrashed: false);
    }

    public async Task DeleteFileAsync(string fileId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileId);
        await driveService.Files.Delete(fileId).ExecuteAsync(cancellationToken);
    }

    public void Dispose() => driveService.Dispose();

    private async Task<string> EnsureFolderCoreAsync(
        string? parentId,
        string folderName,
        CancellationToken cancellationToken)
    {
        string parentClause = string.IsNullOrWhiteSpace(parentId)
            ? "'root' in parents"
            : $"'{EscapeQuery(parentId)}' in parents";

        FilesResource.ListRequest list = driveService.Files.List();
        list.Q = $"{parentClause} and name = '{EscapeQuery(folderName)}' and mimeType = '{FolderMimeType}' and trashed = false";
        list.Fields = "files(id, name)";
        var existing = await list.ExecuteAsync(cancellationToken);
        if (existing.Files is { Count: > 0 } && !string.IsNullOrWhiteSpace(existing.Files[0].Id))
        {
            return existing.Files[0].Id;
        }

        DriveFile folderMetadata = new()
        {
            Name = folderName,
            MimeType = FolderMimeType,
            Parents = string.IsNullOrWhiteSpace(parentId) ? null : [parentId]
        };
        DriveFile created = await driveService.Files.Create(folderMetadata).ExecuteAsync(cancellationToken);
        return created.Id;
    }

    private static string EscapeQuery(string input) =>
        input.Replace("\\", "\\\\").Replace("'", "\\'");
}
