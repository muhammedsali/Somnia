namespace FluentFlyoutWPF.Somnia.Contracts;

// Görev oluşturma ve güncelleme taslağı. // Draft model for creating and updating tasks.
public sealed class TaskDraft
{
    public string Title { get; set; } = string.Empty;

    // Görev açıklaması / notları (Google Tasks ile senkronize edilir). // Task description / notes (synced with Google Tasks).
    public string Notes { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public int Priority { get; set; }

    public bool IsTopPriority { get; set; }

    public DateTime? DueAt { get; set; }
}
