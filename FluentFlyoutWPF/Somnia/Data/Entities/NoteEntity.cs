namespace FluentFlyoutWPF.Somnia.Data.Entities;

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

    public ICollection<NoteChecklistItemEntity> ChecklistItems { get; set; } = new List<NoteChecklistItemEntity>();
}
