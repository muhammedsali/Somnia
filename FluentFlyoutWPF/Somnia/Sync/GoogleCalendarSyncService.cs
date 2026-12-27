using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Data;
using FluentFlyoutWPF.Somnia.Data.Entities;
using FluentFlyoutWPF.Somnia.Sync.Gateways;
using Microsoft.EntityFrameworkCore;

namespace FluentFlyoutWPF.Somnia.Sync;

// Takvim etkinliklerini (RRULE dahil) SQLite ile Google Calendar arasında Last-Write-Wins mantığıyla eşitler.
// Synchronizes calendar events (including RRULE) bidirectionally between SQLite and Google Calendar using Last-Write-Wins.
public sealed class GoogleCalendarSyncService(IDbContextFactory<SomniaDbContext> dbContextFactory)
{
    public async Task<ModuleSyncStats> SyncAsync(
        IGoogleCalendarGateway gateway,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(gateway);

        int pushed = 0;
        int pulled = 0;
        int deleted = 0;

        IReadOnlyList<RemoteCalendarEvent> remoteEvents = await gateway.ListEventsAsync(cancellationToken);
        Dictionary<string, RemoteCalendarEvent> remoteById = remoteEvents
            .Where(item => !string.IsNullOrWhiteSpace(item.Id))
            .ToDictionary(item => item.Id!, StringComparer.Ordinal);

        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        List<CalendarEventEntity> localEvents = await context.CalendarEvents.ToListAsync(cancellationToken);
        HashSet<string> handledRemoteIds = new(StringComparer.Ordinal);

        foreach (CalendarEventEntity local in localEvents)
        {
            // Yerel silme işlemini Google Calendar'a yay. // Propagate local tombstone deletion to Google Calendar.
            if (local.IsDeleted)
            {
                if (!string.IsNullOrWhiteSpace(local.GoogleEventId))
                {
                    handledRemoteIds.Add(local.GoogleEventId);
                    if (remoteById.TryGetValue(local.GoogleEventId, out RemoteCalendarEvent? existingRemote) &&
                        !existingRemote.IsCancelled)
                    {
                        await gateway.DeleteEventAsync(local.GoogleEventId, cancellationToken);
                    }

                    deleted++;
                }

                context.CalendarEvents.Remove(local);
                continue;
            }

            // Henüz buluta gönderilmemiş yerel etkinliği Google Calendar'da oluştur. // Push brand-new local event to Google Calendar.
            if (string.IsNullOrWhiteSpace(local.GoogleEventId))
            {
                RemoteCalendarEvent created = await gateway.CreateEventAsync(ToRemote(local), cancellationToken);
                local.GoogleEventId = created.Id;
                local.UpdatedAt = DateTime.SpecifyKind(created.UpdatedAtUtc, DateTimeKind.Utc);
                if (!string.IsNullOrWhiteSpace(created.Id))
                {
                    handledRemoteIds.Add(created.Id);
                }

                pushed++;
                continue;
            }

            handledRemoteIds.Add(local.GoogleEventId);
            if (!remoteById.TryGetValue(local.GoogleEventId, out RemoteCalendarEvent? remote) || remote.IsCancelled)
            {
                // Google tarafında silinmiş veya iptal edilmişse yerel kaydı temizle. // Remove locally if deleted/cancelled remotely.
                context.CalendarEvents.Remove(local);
                deleted++;
                continue;
            }

            DateTime localUpdatedUtc = DateTime.SpecifyKind(local.UpdatedAt, DateTimeKind.Utc);
            DateTime remoteUpdatedUtc = DateTime.SpecifyKind(remote.UpdatedAtUtc, DateTimeKind.Utc);

            // Last-Write-Wins (1 saniyelik saat farkı toleransı ile). // Last-Write-Wins with 1-second clock skew tolerance.
            if (localUpdatedUtc > remoteUpdatedUtc.AddSeconds(1))
            {
                RemoteCalendarEvent updated = await gateway.UpdateEventAsync(ToRemote(local), cancellationToken);
                local.UpdatedAt = DateTime.SpecifyKind(updated.UpdatedAtUtc, DateTimeKind.Utc);
                pushed++;
            }
            else if (remoteUpdatedUtc > localUpdatedUtc.AddSeconds(1))
            {
                ApplyRemoteToLocal(remote, local);
                pulled++;
            }
        }

        // Yerelde bulunmayan yeni Google Calendar etkinliklerini SQLite'a ekle. // Pull new remote events into SQLite.
        foreach (RemoteCalendarEvent remote in remoteEvents)
        {
            if (remote.IsCancelled || string.IsNullOrWhiteSpace(remote.Id) || handledRemoteIds.Contains(remote.Id))
            {
                continue;
            }

            CalendarEventEntity newLocal = new()
            {
                GoogleEventId = remote.Id,
                EventType = "Meeting"
            };
            ApplyRemoteToLocal(remote, newLocal);
            context.CalendarEvents.Add(newLocal);
            pulled++;
        }

        await context.SaveChangesAsync(cancellationToken);
        return new ModuleSyncStats("Takvim", pushed, pulled, deleted, Succeeded: true);
    }

    private static RemoteCalendarEvent ToRemote(CalendarEventEntity local) =>
        new(
            local.GoogleEventId,
            local.Title,
            local.Description,
            local.Location,
            local.StartAt,
            local.EndAt,
            RruleConverter.ToGoogleRecurrence(local.Frequency, local.Interval, local.WeekdaysMask, local.EndDate),
            DateTime.SpecifyKind(local.UpdatedAt, DateTimeKind.Utc),
            IsCancelled: false);

    private static void ApplyRemoteToLocal(RemoteCalendarEvent remote, CalendarEventEntity local)
    {
        (RecurrenceFrequency freq, int interval, int mask, DateOnly? endDate) =
            RruleConverter.FromGoogleRecurrence(remote.Recurrence, remote.StartLocal.DayOfWeek);

        local.Title = string.IsNullOrWhiteSpace(remote.Title) ? "(Başlıksız Etkinlik)" : remote.Title.Trim();
        local.Description = remote.Description?.Trim() ?? string.Empty;
        local.Location = string.IsNullOrWhiteSpace(remote.Location) ? "Google Takvim" : remote.Location.Trim();
        local.StartAt = remote.StartLocal;
        local.EndAt = remote.EndLocal > remote.StartLocal ? remote.EndLocal : remote.StartLocal.AddHours(1);
        local.Frequency = freq;
        local.Interval = interval;
        local.WeekdaysMask = mask;
        local.EndDate = endDate;
        local.EventType = freq != RecurrenceFrequency.None ? "Routine" : (string.IsNullOrWhiteSpace(local.EventType) ? "Meeting" : local.EventType);
        local.UpdatedAt = DateTime.SpecifyKind(remote.UpdatedAtUtc, DateTimeKind.Utc);
    }
}
