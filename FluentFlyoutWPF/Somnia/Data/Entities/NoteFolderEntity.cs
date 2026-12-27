namespace FluentFlyoutWPF.Somnia.Data.Entities;

// Not klasörü varlığı; Google Drive klasör eşleşmesini saklar. // Note folder entity; stores Google Drive folder mapping.
public sealed class NoteFolderEntity
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public int DisplayOrder { get; set; }

    // Google Drive alt klasör kimliği. // Google Drive subfolder identifier.
    public string? GoogleDriveFolderId { get; set; }

    public ICollection<NoteEntity> Notes { get; set; } = new List<NoteEntity>();
}
