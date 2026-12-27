using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Data;
using FluentFlyoutWPF.Somnia.Data.Entities;
using FluentFlyoutWPF.Somnia.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FluentFlyoutWPF.Somnia.Services;

// Alışkanlık takibi ve seri hesaplaması servisi. // Service for habit tracking and consecutive streak calculation.
public sealed class HabitsService(IDbContextFactory<SomniaDbContext> dbContextFactory) : IHabitsService
{
    public async Task<HabitsOverview> GetOverviewAsync(
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        List<HabitEntity> habits = await context.Habits
            .Include(habit => habit.Logs)
            .OrderBy(habit => habit.Id)
            .ToListAsync(cancellationToken);

        DateOnly weekStart = date.AddDays(-6);
        List<HabitSummary> summaries = [];
        int completedToday = 0;

        foreach (HabitEntity habit in habits)
        {
            HashSet<DateOnly> completedDates = habit.Logs
                .Select(log => log.CompletedDate)
                .ToHashSet();
            bool isDoneToday = completedDates.Contains(date);
            if (isDoneToday)
            {
                completedToday++;
            }

            int streak = CalculateStreak(date, completedDates, isDoneToday);
            HabitDayStatus[] sevenDays = Enumerable.Range(0, 7)
                .Select(offset =>
                {
                    DateOnly day = weekStart.AddDays(offset);
                    string label = SomniaFormatters.TurkishCulture.DateTimeFormat.GetAbbreviatedDayName(day.DayOfWeek);
                    return new HabitDayStatus(day, label, completedDates.Contains(day));
                })
                .ToArray();

            summaries.Add(new HabitSummary(
                habit.Id,
                habit.Name,
                habit.Description,
                habit.Category,
                isDoneToday,
                streak,
                sevenDays));
        }

        return new HabitsOverview(date, summaries.Count, completedToday, summaries);
    }

    public async Task<int> CreateHabitAsync(HabitDraft draft, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ArgumentException.ThrowIfNullOrWhiteSpace(draft.Name);

        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        HabitEntity entity = new()
        {
            Name = draft.Name.Trim(),
            Description = draft.Description?.Trim() ?? string.Empty,
            Category = string.IsNullOrWhiteSpace(draft.Category) ? "Genel" : draft.Category.Trim(),
            CreatedAt = DateTime.UtcNow
        };
        context.Habits.Add(entity);
        await context.SaveChangesAsync(cancellationToken);
        return entity.Id;
    }

    public async Task ToggleCompletionAsync(
        int habitId,
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        bool exists = await context.Habits.AnyAsync(habit => habit.Id == habitId, cancellationToken);
        if (!exists)
        {
            throw new KeyNotFoundException($"Habit '{habitId}' was not found.");
        }

        HabitLogEntity? log = await context.HabitLogs
            .SingleOrDefaultAsync(
                candidate => candidate.HabitId == habitId && candidate.CompletedDate == date,
                cancellationToken);

        if (log is null)
        {
            context.HabitLogs.Add(new HabitLogEntity
            {
                HabitId = habitId,
                CompletedDate = date,
                CompletedAt = DateTime.UtcNow
            });
        }
        else
        {
            context.HabitLogs.Remove(log);
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteHabitAsync(int habitId, CancellationToken cancellationToken = default)
    {
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        HabitEntity? habit = await context.Habits
            .SingleOrDefaultAsync(candidate => candidate.Id == habitId, cancellationToken);
        if (habit is null)
        {
            return;
        }

        context.Habits.Remove(habit);
        await context.SaveChangesAsync(cancellationToken);
    }

    private static int CalculateStreak(DateOnly date, HashSet<DateOnly> completedDates, bool doneToday)
    {
        DateOnly current = doneToday ? date : date.AddDays(-1);
        int streak = 0;
        while (completedDates.Contains(current))
        {
            streak++;
            current = current.AddDays(-1);
        }

        return streak;
    }
}
