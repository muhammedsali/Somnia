namespace FluentFlyoutWPF.Somnia.Contracts;

public enum RecurrenceFrequency
{
    None,
    Daily,
    Weekly
}

public sealed class CalendarEventDraft
{
    public string Title { get; set; } = string.Empty;

    public DateOnly StartDate { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeSpan Duration { get; set; }

    public string EventType { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public RecurrenceFrequency Frequency { get; set; }

    public int Interval { get; set; } = 1;

    public IReadOnlyList<DayOfWeek> SelectedWeekdays { get; set; } = [];

    public DateOnly? EndDate { get; set; }
}
