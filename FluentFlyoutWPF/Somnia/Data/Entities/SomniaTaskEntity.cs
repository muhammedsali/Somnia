namespace FluentFlyoutWPF.Somnia.Data.Entities;

// Görev varlığı; açıklama ve Google Tasks senkronizasyon alanlarını içerir. // Task entity; includes notes and Google Tasks sync fields.
public sealed class SomniaTaskEntity
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    // Görev açıklaması / notları. // Task description / notes.
    public string Notes { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public int Priority { get; set; }

    public bool IsTopPriority { get; set; }

    public DateTime? DueAt { get; set; }

    public bool IsCompleted { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    // Google Tasks görev kimliği. // Google Tasks remote task identifier.
    public string? GoogleTaskId { get; set; }

    // Google Tasks liste kimliği. // Google Tasks remote task list identifier.
    public string? GoogleTaskListId { get; set; }

    // Silinmiş kayıt işareti (çift yönlü senkronizasyon için). // Soft-delete tombstone flag (for two-way synchronization).
    public bool IsDeleted { get; set; }
}
