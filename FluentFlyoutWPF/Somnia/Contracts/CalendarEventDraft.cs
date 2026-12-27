namespace FluentFlyoutWPF.Somnia.Contracts;

public enum RecurrenceFrequency
{
    None,
    Daily,
    Weekly
}

// Takvim etkinliği oluşturma / düzenleme taslağı. // Draft model for creating / editing calendar events.
public sealed class CalendarEventDraft
{
    public string Title { get; set; } = string.Empty;

    // Etkinlik açıklaması (Google Calendar açıklaması ile eşleşir). // Event description (maps to Google Calendar description).
    public string Description { get; set; } = string.Empty;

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
