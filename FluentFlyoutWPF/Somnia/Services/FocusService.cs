using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Data;
using FluentFlyoutWPF.Somnia.Data.Entities;
using FluentFlyoutWPF.Somnia.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FluentFlyoutWPF.Somnia.Services;

// Pomodoro / odak oturumlarını SQLite veritabanında yöneten servis. // Service managing Pomodoro / focus sessions in SQLite.
public sealed class FocusService(IDbContextFactory<SomniaDbContext> dbContextFactory) : IFocusService
{
    public async Task<FocusOverview> GetOverviewAsync(
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        List<FocusSessionEntity> sessions = await context.FocusSessions
            .OrderByDescending(session => session.CompletedAt)
            .ThenByDescending(session => session.Id)
            .Take(50)
            .ToListAsync(cancellationToken);

        DateOnly weekStart = date.AddDays(-6);
        int todayMinutes = 0;
        int todayCount = 0;
        int weeklyMinutes = 0;

        foreach (FocusSessionEntity session in sessions)
        {
            DateTimeOffset localCompleted = ToLocalTime(session.CompletedAt);
            DateOnly localDate = DateOnly.FromDateTime(localCompleted.DateTime);

            if (session.SessionType.Equals("Focus", StringComparison.OrdinalIgnoreCase))
            {
                if (localDate == date)
                {
                    todayMinutes += session.DurationMinutes;
                    todayCount++;
                }

                if (localDate >= weekStart && localDate <= date)
                {
                    weeklyMinutes += session.DurationMinutes;
                }
            }
        }

        FocusSessionSummary[] recent = sessions
            .Take(15)
            .Select(session => new FocusSessionSummary(
                session.Id,
                session.Title,
                session.DurationMinutes,
                session.SessionType,
                ToLocalTime(session.CompletedAt)))
            .ToArray();

        return new FocusOverview(todayMinutes, todayCount, weeklyMinutes, recent);
    }

    public async Task<int> RecordSessionAsync(
        FocusSessionDraft draft,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(draft);
        if (draft.DurationMinutes <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(draft), "Focus duration must be positive.");
        }

        string title = string.IsNullOrWhiteSpace(draft.Title) ? "Odak Oturumu" : draft.Title.Trim();
        string sessionType = string.IsNullOrWhiteSpace(draft.SessionType) ? "Focus" : draft.SessionType.Trim();

        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        FocusSessionEntity entity = new()
        {
            Title = title,
            DurationMinutes = draft.DurationMinutes,
            SessionType = sessionType,
            CompletedAt = DateTime.UtcNow
        };
        context.FocusSessions.Add(entity);
        await context.SaveChangesAsync(cancellationToken);
        return entity.Id;
    }

    public async Task DeleteSessionAsync(int sessionId, CancellationToken cancellationToken = default)
    {
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        FocusSessionEntity? entity = await context.FocusSessions
            .SingleOrDefaultAsync(session => session.Id == sessionId, cancellationToken);
        if (entity is null)
        {
            return;
        }

        context.FocusSessions.Remove(entity);
        await context.SaveChangesAsync(cancellationToken);
    }

    private static DateTimeOffset ToLocalTime(DateTime utcDateTime) =>
        new DateTimeOffset(DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc)).ToLocalTime();
}
