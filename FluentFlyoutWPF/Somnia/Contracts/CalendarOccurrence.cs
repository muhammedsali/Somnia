namespace FluentFlyoutWPF.Somnia.Contracts;

// Belirli bir tarih aralığına açılmış takvim etkinliği örneği. // Calendar event occurrence expanded into a requested date range.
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
    DateOnly? EndDate,
    string Description = "");
