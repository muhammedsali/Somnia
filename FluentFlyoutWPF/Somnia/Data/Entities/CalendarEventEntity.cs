using FluentFlyoutWPF.Somnia.Contracts;

namespace FluentFlyoutWPF.Somnia.Data.Entities;

public sealed class CalendarEventEntity
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public DateTime StartAt { get; set; }

    public DateTime EndAt { get; set; }

    public string EventType { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public RecurrenceFrequency Frequency { get; set; }

    public int Interval { get; set; } = 1;

    public int WeekdaysMask { get; set; }

    public DateOnly? EndDate { get; set; }
}
