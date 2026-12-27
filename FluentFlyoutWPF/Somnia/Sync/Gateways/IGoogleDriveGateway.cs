namespace FluentFlyoutWPF.Somnia.Sync.Gateways;

// Google Drive 'Somnia/Notlar' altındaki tek bir Markdown not dosyası taşıyıcısı.
// Data transfer object for a Markdown note file under Google Drive 'Somnia/Notlar'.
public sealed record RemoteDriveNoteFile(
    string Id,
    string FileName,
    string FolderName,
    string Content,
    DateTime ModifiedTimeUtc,
    bool IsTrashed);

// Google Drive API v3 soyutlama arayüzü. // Abstraction gateway for Google Drive API v3.
public interface IGoogleDriveGateway
{
    Task<string> EnsureNotesRootFolderAsync(CancellationToken cancellationToken = default);

    Task<string> EnsureSubFolderAsync(string parentFolderId, string folderName, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RemoteDriveNoteFile>> ListNoteFilesAsync(string notesRootFolderId, CancellationToken cancellationToken = default);

    Task<RemoteDriveNoteFile> CreateNoteFileAsync(
        string folderId,
        string fileName,
        string folderName,
        string markdownContent,
        CancellationToken cancellationToken = default);

    Task<RemoteDriveNoteFile> UpdateNoteFileAsync(
        string fileId,
        string fileName,
        string folderName,
        string markdownContent,
        CancellationToken cancellationToken = default);

    Task DeleteFileAsync(string fileId, CancellationToken cancellationToken = default);
}
