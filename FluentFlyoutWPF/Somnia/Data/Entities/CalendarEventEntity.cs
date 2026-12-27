using FluentFlyoutWPF.Somnia.Contracts;

namespace FluentFlyoutWPF.Somnia.Data.Entities;

// Takvim etkinliği varlığı; tekrarlama kuralları ve Google Calendar eşleşmesini tutar. // Calendar event entity; holds recurrence rules and Google Calendar mapping.
public sealed class CalendarEventEntity
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    // Etkinlik açıklaması. // Event description.
    public string Description { get; set; } = string.Empty;

    public DateTime StartAt { get; set; }

    public DateTime EndAt { get; set; }

    public string EventType { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public RecurrenceFrequency Frequency { get; set; }

    public int Interval { get; set; } = 1;

    public int WeekdaysMask { get; set; }

    public DateOnly? EndDate { get; set; }

    // Google Calendar etkinlik kimliği. // Google Calendar remote event identifier.
    public string? GoogleEventId { get; set; }

    // Son güncelleme zaman damgası (UTC, Last-Write-Wins için). // Last updated timestamp (UTC, for Last-Write-Wins resolution).
    public DateTime UpdatedAt { get; set; }

    // Silinmiş etkinlik işareti. // Soft-delete tombstone flag.
    public bool IsDeleted { get; set; }
}
