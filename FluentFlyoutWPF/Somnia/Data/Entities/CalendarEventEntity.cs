namespace FluentFlyoutWPF.Somnia.Data.Entities;

public sealed class CalendarEventEntity
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public DateTime StartAt { get; set; }

    public DateTime EndAt { get; set; }

    public string EventType { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;
}
