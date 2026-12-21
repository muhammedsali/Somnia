namespace FluentFlyoutWPF.Somnia.Contracts;

public sealed class TaskDraft
{
    public string Title { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public int Priority { get; set; }

    public bool IsTopPriority { get; set; }

    public DateTime? DueAt { get; set; }
}
