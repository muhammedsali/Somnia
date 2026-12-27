namespace FluentFlyoutWPF.Somnia.Sync.Gateways;

// Google Calendar API'den gelen veya gönderilen etkinlik veri taşıyıcısı.
// Data transfer object representing a Google Calendar event.
public sealed record RemoteCalendarEvent(
    string? Id,
    string Title,
    string Description,
    string Location,
    DateTime StartLocal,
    DateTime EndLocal,
    IList<string>? Recurrence,
    DateTime UpdatedAtUtc,
    bool IsCancelled);

// Google Calendar API soyutlama arayüzü (SOLID - Bağımlılık Tersine Çevirme).
// Abstraction gateway for Google Calendar API v3 (SOLID - Dependency Inversion).
public interface IGoogleCalendarGateway
{
    Task<IReadOnlyList<RemoteCalendarEvent>> ListEventsAsync(CancellationToken cancellationToken = default);

    Task<RemoteCalendarEvent> CreateEventAsync(RemoteCalendarEvent remoteEvent, CancellationToken cancellationToken = default);

    Task<RemoteCalendarEvent> UpdateEventAsync(RemoteCalendarEvent remoteEvent, CancellationToken cancellationToken = default);

    Task DeleteEventAsync(string googleEventId, CancellationToken cancellationToken = default);
}
