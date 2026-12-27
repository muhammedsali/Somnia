using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Data;
using FluentFlyoutWPF.Somnia.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace FluentFlyoutWPF.Somnia.Services;

public sealed class CalendarService(IDbContextFactory<SomniaDbContext> dbContextFactory)
{
    public async Task<IReadOnlyList<CalendarOccurrence>> GetOccurrencesAsync(
        DateOnly from,
        DateOnly through,
        CancellationToken cancellationToken = default)
    {
        if (through < from)
        {
            throw new ArgumentOutOfRangeException(nameof(through), "The end date must not precede the start date.");
        }

        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        List<CalendarEventEntity> series = await context.CalendarEvents
            .Where(calendarEvent => !calendarEvent.IsDeleted)
            .OrderBy(calendarEvent => calendarEvent.StartAt)
            .ThenBy(calendarEvent => calendarEvent.Id)
            .ToListAsync(cancellationToken);
        List<CalendarOccurrence> occurrences = [];
        foreach (CalendarEventEntity calendarEvent in series)
        {
            cancellationToken.ThrowIfCancellationRequested();
            DateOnly startDate = DateOnly.FromDateTime(calendarEvent.StartAt);
            DateOnly lastDate = calendarEvent.EndDate is DateOnly endDate && endDate < through
                ? endDate
                : through;
            DateOnly firstDate = from > startDate ? from : startDate;
            if (firstDate > lastDate)
            {
                continue;
            }

            for (DateOnly date = firstDate; ;)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (OccursOn(calendarEvent, startDate, date))
                {
                    DateTime startAt = date.ToDateTime(TimeOnly.FromDateTime(calendarEvent.StartAt), DateTimeKind.Unspecified);
                    occurrences.Add(new CalendarOccurrence(
                        ToPublicId(calendarEvent.Id),
                        calendarEvent.Title,
                        startAt,
                        startAt.Add(calendarEvent.EndAt - calendarEvent.StartAt),
                        calendarEvent.StartAt,
                        calendarEvent.EventType,
                        calendarEvent.Location,
                        calendarEvent.Frequency,
                        calendarEvent.Interval,
                        DecodeWeekdays(calendarEvent.WeekdaysMask),
                        calendarEvent.EndDate,
                        calendarEvent.Description));
                }

                if (date == lastDate)
                {
                    break;
                }

                date = date.AddDays(1);
            }
        }

        return occurrences
            .OrderBy(occurrence => occurrence.StartAt)
            .ThenBy(occurrence => occurrence.EventId)
            .ToArray();
    }

    public async Task<Guid> CreateAsync(
        CalendarEventDraft draft,
        CancellationToken cancellationToken = default)
    {
        ValidateDraft(draft);
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        CalendarEventEntity calendarEvent = new();
        ApplyDraft(calendarEvent, draft);
        context.CalendarEvents.Add(calendarEvent);
        await context.SaveChangesAsync(cancellationToken);
        return ToPublicId(calendarEvent.Id);
    }

    public async Task UpdateAsync(
        Guid eventId,
        CalendarEventDraft draft,
        CancellationToken cancellationToken = default)
    {
        ValidateDraft(draft);
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        int id = FromPublicId(eventId);
        CalendarEventEntity calendarEvent = await context.CalendarEvents.SingleOrDefaultAsync(
                candidate => candidate.Id == id && !candidate.IsDeleted,
                cancellationToken)
            ?? throw new KeyNotFoundException($"Calendar event '{eventId}' was not found.");
        ApplyDraft(calendarEvent, draft);
        await context.SaveChangesAsync(cancellationToken);
    }

    // Takvim etkinliğini siler; Google Calendar ile eşleşmişse silme işareti bırakır.
    // Deletes a calendar event; soft-deletes when linked to Google Calendar so sync removes it remotely.
    public async Task DeleteAsync(
        Guid eventId,
        CancellationToken cancellationToken = default)
    {
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        int id = FromPublicId(eventId);
        CalendarEventEntity? calendarEvent = await context.CalendarEvents.SingleOrDefaultAsync(
            candidate => candidate.Id == id,
            cancellationToken);
        if (calendarEvent is null)
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(calendarEvent.GoogleEventId))
        {
            calendarEvent.IsDeleted = true;
            calendarEvent.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            context.CalendarEvents.Remove(calendarEvent);
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private static bool OccursOn(CalendarEventEntity calendarEvent, DateOnly startDate, DateOnly date)
    {
        int dayOffset = date.DayNumber - startDate.DayNumber;
        return calendarEvent.Frequency switch
        {
            RecurrenceFrequency.None => dayOffset == 0,
            RecurrenceFrequency.Daily => dayOffset % calendarEvent.Interval == 0,
            RecurrenceFrequency.Weekly =>
                WeeksSinceStart(startDate, date) % calendarEvent.Interval == 0 &&
                (calendarEvent.WeekdaysMask & (1 << (int)date.DayOfWeek)) != 0,
            _ => throw new InvalidOperationException($"Unknown recurrence frequency '{calendarEvent.Frequency}'.")
        };
    }

    private static void ApplyDraft(CalendarEventEntity calendarEvent, CalendarEventDraft draft)
    {
        DateTime startAt = draft.StartDate.ToDateTime(draft.StartTime, DateTimeKind.Unspecified);
        calendarEvent.Title = draft.Title.Trim();
        calendarEvent.Description = draft.Description?.Trim() ?? string.Empty;
        calendarEvent.StartAt = startAt;
        calendarEvent.EndAt = startAt.Add(draft.Duration);
        calendarEvent.EventType = draft.EventType.Trim();
        calendarEvent.Location = draft.Location.Trim();
        calendarEvent.Frequency = draft.Frequency;
        calendarEvent.Interval = draft.Interval;
        calendarEvent.WeekdaysMask = EncodeWeekdays(draft.SelectedWeekdays);
        calendarEvent.EndDate = draft.Frequency == RecurrenceFrequency.None ? null : draft.EndDate;
        calendarEvent.UpdatedAt = DateTime.UtcNow;
    }

    private static void ValidateDraft(CalendarEventDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ArgumentException.ThrowIfNullOrWhiteSpace(draft.Title);
        ArgumentException.ThrowIfNullOrWhiteSpace(draft.EventType);
        ArgumentException.ThrowIfNullOrWhiteSpace(draft.Location);
        ArgumentNullException.ThrowIfNull(draft.SelectedWeekdays);
        if (draft.Duration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(draft), "Event duration must be positive.");
        }

        if (!Enum.IsDefined(draft.Frequency))
        {
            throw new ArgumentOutOfRangeException(nameof(draft), "Unknown recurrence frequency.");
        }

        if (draft.Interval < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(draft), "Event interval must be at least one.");
        }

        if (draft.Frequency == RecurrenceFrequency.Weekly && draft.SelectedWeekdays.Count == 0)
        {
            throw new ArgumentException("Select at least one weekday for a weekly event.", nameof(draft));
        }

        if (draft.EndDate is DateOnly endDate && endDate < draft.StartDate)
        {
            throw new ArgumentException("The recurrence end date must not precede the start date.", nameof(draft));
        }
    }

    private static int EncodeWeekdays(IEnumerable<DayOfWeek> weekdays)
    {
        int mask = 0;
        foreach (DayOfWeek weekday in weekdays.Distinct())
        {
            if (!Enum.IsDefined(weekday))
            {
                throw new ArgumentOutOfRangeException(nameof(weekdays), "Unknown weekday.");
            }

            mask |= 1 << (int)weekday;
        }

        return mask;
    }

    private static IReadOnlyList<DayOfWeek> DecodeWeekdays(int mask) =>
        Enum.GetValues<DayOfWeek>()
            .Where(day => (mask & (1 << (int)day)) != 0)
            .ToArray();

    private static int DaysSinceMonday(DayOfWeek day) =>
        ((int)day + 6) % 7;

    private static int WeeksSinceStart(DateOnly startDate, DateOnly date)
    {
        int startWeek = startDate.DayNumber - DaysSinceMonday(startDate.DayOfWeek);
        int occurrenceWeek = date.DayNumber - DaysSinceMonday(date.DayOfWeek);
        return (occurrenceWeek - startWeek) / 7;
    }

    private static Guid ToPublicId(int id) =>
        new(id, (short)0x4341, 0, new byte[8]);

    private static int FromPublicId(Guid id)
    {
        byte[] bytes = id.ToByteArray();
        byte[] expected = ToPublicId(1).ToByteArray();
        int entityId = BitConverter.ToInt32(bytes, 0);
        if (id == Guid.Empty || !bytes.Skip(4).SequenceEqual(expected.Skip(4)) || entityId <= 0)
        {
            throw new ArgumentException("The identifier is not a valid Somnia calendar event identifier.", nameof(id));
        }

        return entityId;
    }
}
