namespace FluentFlyoutWPF.Somnia.Data.Entities;

// Not veritabanı varlığı; Google Drive senkronizasyon kimliğini de tutar. // Note database entity; also stores Google Drive sync identifier.
public sealed class NoteEntity
{
    public int Id { get; set; }

    public int FolderId { get; set; }

    public NoteFolderEntity Folder { get; set; } = null!;

    public string Title { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public string Tag { get; set; } = string.Empty;

    public string Color { get; set; } = string.Empty;

    public bool IsPinned { get; set; }

    public bool IsArchived { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    // Google Drive dosya kimliği (çift yönlü senkronizasyon için). // Google Drive file ID (for two-way synchronization).
    public string? GoogleDriveFileId { get; set; }

    // Yerel silme işareti (bulut silme yayılımı için). // Soft-delete tombstone flag (for cloud delete propagation).
    public bool IsDeleted { get; set; }

    public ICollection<NoteChecklistItemEntity> ChecklistItems { get; set; } = new List<NoteChecklistItemEntity>();
}
