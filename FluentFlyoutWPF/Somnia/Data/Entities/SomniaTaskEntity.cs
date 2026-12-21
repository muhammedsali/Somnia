namespace FluentFlyoutWPF.Somnia.Data.Entities;

public sealed class SomniaTaskEntity
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public int Priority { get; set; }

    public bool IsTopPriority { get; set; }

    public DateTime? DueAt { get; set; }

    public bool IsCompleted { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
