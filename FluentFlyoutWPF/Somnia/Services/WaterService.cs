using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Data;
using FluentFlyoutWPF.Somnia.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace FluentFlyoutWPF.Somnia.Services;

public sealed class WaterService(IDbContextFactory<SomniaDbContext> dbContextFactory)
{
    private const int HistoryDays = 7;

    public async Task<WaterOverview> GetOverviewAsync(
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        List<WaterDayGoalEntity> goals = await context.WaterDayGoals
            .Where(goal => goal.LocalDate <= date)
            .OrderBy(goal => goal.LocalDate)
            .ToListAsync(cancellationToken);
        DateTime endUtc = GetLocalDayStartUtc(date.AddDays(1));
        List<WaterIntakeEntity> storedIntakes = await context.WaterIntakes
            .Where(intake => intake.RecordedAt < endUtc)
            .OrderBy(intake => intake.RecordedAt)
            .ThenBy(intake => intake.Id)
            .ToListAsync(cancellationToken);
        Dictionary<DateOnly, List<WaterIntakeEntity>> intakesByDate = storedIntakes
            .GroupBy(intake => GetLocalDate(intake.RecordedAt))
            .ToDictionary(group => group.Key, group => group.ToList());

        int targetMl = GetTargetForDate(date, goals);
        List<WaterIntakeEntity> dayIntakes = intakesByDate.GetValueOrDefault(date) ?? [];
        int totalMl = dayIntakes.Sum(intake => intake.AmountMl);
        bool goalMet = totalMl >= targetMl;
        int streakDays = GetStreak(date, goals, intakesByDate, goalMet);
        WaterIntakeOverview[] intakeOverview = dayIntakes
            .OrderByDescending(intake => intake.RecordedAt)
            .ThenByDescending(intake => intake.Id)
            .Select(intake => new WaterIntakeOverview(
                ToPublicId(intake.Id),
                intake.AmountMl,
                intake.Label,
                new DateTimeOffset(DateTime.SpecifyKind(intake.RecordedAt, DateTimeKind.Utc)).ToLocalTime()))
            .ToArray();
        DateOnly historyStart = date.AddDays(-(HistoryDays - 1));
        WaterDayOverview[] history = Enumerable.Range(0, HistoryDays)
            .Select(offset =>
            {
                DateOnly historyDate = historyStart.AddDays(offset);
                int historyTotal = (intakesByDate.GetValueOrDefault(historyDate) ?? [])
                    .Sum(intake => intake.AmountMl);
                int historyTarget = GetTargetForDate(historyDate, goals);
                return new WaterDayOverview(
                    historyDate,
                    historyTarget,
                    historyTotal,
                    historyTotal >= historyTarget);
            })
            .ToArray();

        return new WaterOverview(
            date,
            targetMl,
            totalMl,
            Math.Max(0, targetMl - totalMl),
            streakDays,
            goalMet,
            intakeOverview,
            history);
    }

    public async Task<Guid> AddIntakeAsync(
        int amountMl,
        string label,
        DateTimeOffset occurredAt,
        CancellationToken cancellationToken = default)
    {
        if (amountMl <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amountMl), "Water intake must be positive.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        WaterIntakeEntity intake = new()
        {
            AmountMl = amountMl,
            Label = label.Trim(),
            RecordedAt = occurredAt.UtcDateTime
        };
        context.WaterIntakes.Add(intake);
        await context.SaveChangesAsync(cancellationToken);
        return ToPublicId(intake.Id);
    }

    public async Task SetDailyGoalAsync(
        DateOnly effectiveDate,
        int targetMl,
        CancellationToken cancellationToken = default)
    {
        if (targetMl <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(targetMl), "Daily water target must be positive.");
        }

        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        WaterDayGoalEntity? goal = await context.WaterDayGoals.SingleOrDefaultAsync(
            candidate => candidate.LocalDate == effectiveDate,
            cancellationToken);
        if (goal is null)
        {
            context.WaterDayGoals.Add(new WaterDayGoalEntity
            {
                LocalDate = effectiveDate,
                TargetMl = targetMl
            });
        }
        else
        {
            goal.TargetMl = targetMl;
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    // Hatalı veya iptal edilen su tüketim kaydını siler. // Deletes an erroneous or canceled water intake entry.
    public async Task DeleteIntakeAsync(
        Guid intakeId,
        CancellationToken cancellationToken = default)
    {
        int entityId = FromPublicId(intakeId);
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        WaterIntakeEntity? entity = await context.WaterIntakes.SingleOrDefaultAsync(
            candidate => candidate.Id == entityId,
            cancellationToken);
        if (entity is null)
        {
            return;
        }

        context.WaterIntakes.Remove(entity);
        await context.SaveChangesAsync(cancellationToken);
    }

    private static int GetStreak(
        DateOnly date,
        IReadOnlyList<WaterDayGoalEntity> goals,
        IReadOnlyDictionary<DateOnly, List<WaterIntakeEntity>> intakesByDate,
        bool requestedDateGoalMet)
    {
        DateOnly today = DateOnly.FromDateTime(DateTime.Now);
        DateOnly current = date;
        int streak = 0;
        if (date == today && !requestedDateGoalMet)
        {
            current = current.AddDays(-1);
        }

        while (current <= today)
        {
            int total = (intakesByDate.GetValueOrDefault(current) ?? [])
                .Sum(intake => intake.AmountMl);
            if (total < GetTargetForDate(current, goals))
            {
                break;
            }

            streak++;
            current = current.AddDays(-1);
        }

        return streak;
    }

    private static int GetTargetForDate(DateOnly date, IReadOnlyList<WaterDayGoalEntity> goals)
    {
        for (int index = goals.Count - 1; index >= 0; index--)
        {
            if (goals[index].LocalDate <= date)
            {
                return goals[index].TargetMl;
            }
        }

        return SomniaDefaults.InitialWaterTargetMl;
    }

    private static DateOnly GetLocalDate(DateTime utcDateTime) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc),
            TimeZoneInfo.Local));

    private static DateTime GetLocalDayStartUtc(DateOnly date)
    {
        DateTime localStart = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        TimeZoneInfo localTimeZone = TimeZoneInfo.Local;
        while (localTimeZone.IsInvalidTime(localStart))
        {
            localStart = localStart.AddMinutes(1);
        }

        return TimeZoneInfo.ConvertTimeToUtc(localStart, localTimeZone);
    }

    private static Guid ToPublicId(int id) =>
        new(id, (short)0x5749, 0, new byte[8]);

    private static int FromPublicId(Guid id)
    {
        byte[] bytes = id.ToByteArray();
        byte[] expected = ToPublicId(1).ToByteArray();
        int entityId = BitConverter.ToInt32(bytes, 0);
        if (id == Guid.Empty || !bytes.Skip(4).SequenceEqual(expected.Skip(4)) || entityId <= 0)
        {
            throw new ArgumentException("The identifier is not a valid Somnia water intake identifier.", nameof(id));
        }

        return entityId;
    }

}
