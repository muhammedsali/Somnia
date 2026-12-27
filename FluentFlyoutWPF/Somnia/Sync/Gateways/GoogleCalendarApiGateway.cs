using Google.Apis.Auth.OAuth2;
using Google.Apis.Calendar.v3;
using Google.Apis.Calendar.v3.Data;
using Google.Apis.Services;

namespace FluentFlyoutWPF.Somnia.Sync.Gateways;

// Resmi Google.Apis.Calendar.v3 istemcisi ile gerçek Google Calendar ağ geçidi.
// Live Google Calendar API v3 gateway powered by official Google.Apis.Calendar.v3 client.
public sealed class GoogleCalendarApiGateway(UserCredential credential) : IGoogleCalendarGateway, IDisposable
{
    private const string PrimaryCalendarId = "primary";

    private readonly CalendarService calendarService = new(new BaseClientService.Initializer
    {
        HttpClientInitializer = credential,
        ApplicationName = "Somnia"
    });

    public async Task<IReadOnlyList<RemoteCalendarEvent>> ListEventsAsync(CancellationToken cancellationToken = default)
    {
        List<RemoteCalendarEvent> results = [];
        string? pageToken = null;

        do
        {
            EventsResource.ListRequest request = calendarService.Events.List(PrimaryCalendarId);
            request.ShowDeleted = true;
            request.SingleEvents = false;
            request.MaxResults = 250;
            request.PageToken = pageToken;

            Events response = await request.ExecuteAsync(cancellationToken);
            if (response.Items is not null)
            {
                foreach (Event item in response.Items)
                {
                    if (TryMapFromGoogle(item, out RemoteCalendarEvent? mapped) && mapped is not null)
                    {
                        results.Add(mapped);
                    }
                }
            }

            pageToken = response.NextPageToken;
        } while (!string.IsNullOrEmpty(pageToken));

        return results;
    }

    public async Task<RemoteCalendarEvent> CreateEventAsync(
        RemoteCalendarEvent remoteEvent,
        CancellationToken cancellationToken = default)
    {
        Event payload = MapToGoogle(remoteEvent);
        Event created = await calendarService.Events
            .Insert(payload, PrimaryCalendarId)
            .ExecuteAsync(cancellationToken);
        return TryMapFromGoogle(created, out RemoteCalendarEvent? mapped) && mapped is not null
            ? mapped
            : remoteEvent with { Id = created.Id, UpdatedAtUtc = DateTime.UtcNow };
    }

    public async Task<RemoteCalendarEvent> UpdateEventAsync(
        RemoteCalendarEvent remoteEvent,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(remoteEvent.Id);
        Event payload = MapToGoogle(remoteEvent);
        Event updated = await calendarService.Events
            .Update(payload, PrimaryCalendarId, remoteEvent.Id)
            .ExecuteAsync(cancellationToken);
        return TryMapFromGoogle(updated, out RemoteCalendarEvent? mapped) && mapped is not null
            ? mapped
            : remoteEvent with { UpdatedAtUtc = DateTime.UtcNow };
    }

    public async Task DeleteEventAsync(string googleEventId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(googleEventId);
        await calendarService.Events
            .Delete(PrimaryCalendarId, googleEventId)
            .ExecuteAsync(cancellationToken);
    }

    public void Dispose() => calendarService.Dispose();

    private static Event MapToGoogle(RemoteCalendarEvent source)
    {
        DateTimeOffset startOffset = new(DateTime.SpecifyKind(source.StartLocal, DateTimeKind.Local));
        DateTimeOffset endOffset = new(DateTime.SpecifyKind(source.EndLocal, DateTimeKind.Local));
        string ianaTimeZone = TimeZoneInfo.TryConvertWindowsIdToIanaId(TimeZoneInfo.Local.Id, out string? iana)
            ? iana
            : "Europe/Istanbul";

        return new Event
        {
            Summary = source.Title,
            Description = source.Description,
            Location = source.Location,
            Start = new EventDateTime
            {
                DateTimeDateTimeOffset = startOffset,
                TimeZone = ianaTimeZone
            },
            End = new EventDateTime
            {
                DateTimeDateTimeOffset = endOffset,
                TimeZone = ianaTimeZone
            },
            Recurrence = source.Recurrence
        };
    }

    private static bool TryMapFromGoogle(Event item, out RemoteCalendarEvent? mapped)
    {
        if (string.IsNullOrWhiteSpace(item.Id))
        {
            mapped = null;
            return false;
        }

        bool isCancelled = string.Equals(item.Status, "cancelled", StringComparison.OrdinalIgnoreCase);
        DateTime updatedUtc = item.UpdatedDateTimeOffset?.UtcDateTime ?? DateTime.UtcNow;

        if (isCancelled)
        {
            mapped = new RemoteCalendarEvent(
                item.Id,
                item.Summary ?? string.Empty,
                item.Description ?? string.Empty,
                item.Location ?? string.Empty,
                DateTime.MinValue,
                DateTime.MinValue,
                null,
                updatedUtc,
                IsCancelled: true);
            return true;
        }

        DateTime startLocal;
        DateTime endLocal;
        if (item.Start?.DateTimeDateTimeOffset is DateTimeOffset startDto)
        {
            startLocal = startDto.ToLocalTime().DateTime;
            endLocal = item.End?.DateTimeDateTimeOffset is DateTimeOffset endDto
                ? endDto.ToLocalTime().DateTime
                : startLocal.AddHours(1);
        }
        else if (!string.IsNullOrWhiteSpace(item.Start?.Date) &&
                 DateOnly.TryParse(item.Start.Date, out DateOnly allDayStart))
        {
            startLocal = allDayStart.ToDateTime(new TimeOnly(9, 0));
            endLocal = startLocal.AddHours(1);
        }
        else
        {
            mapped = null;
            return false;
        }

        if (endLocal <= startLocal)
        {
            endLocal = startLocal.AddMinutes(30);
        }

        mapped = new RemoteCalendarEvent(
            item.Id,
            item.Summary ?? "(Başlıksız Etkinlik)",
            item.Description ?? string.Empty,
            item.Location ?? string.Empty,
            DateTime.SpecifyKind(startLocal, DateTimeKind.Unspecified),
            DateTime.SpecifyKind(endLocal, DateTimeKind.Unspecified),
            item.Recurrence,
            updatedUtc,
            IsCancelled: false);
        return true;
    }
}
