namespace FluentFlyoutWPF.Somnia.Contracts;

public sealed record CalendarOccurrence(
    Guid EventId,
    string Title,
    DateTime StartAt,
    DateTime EndAt,
    DateTime SeriesStartAt,
    string EventType,
    string Location,
    RecurrenceFrequency Frequency,
    int Interval,
    IReadOnlyList<DayOfWeek> SelectedWeekdays,
    DateOnly? EndDate);
