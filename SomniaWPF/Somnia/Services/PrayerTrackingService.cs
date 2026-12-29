// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.EntityFrameworkCore;
using SomniaWPF.Somnia.Contracts;
using SomniaWPF.Somnia.Data;
using SomniaWPF.Somnia.Data.Entities;
using SomniaWPF.Somnia.Services.Interfaces;

namespace SomniaWPF.Somnia.Services;

// Günlük 5 vakit namaz takibi, ek ibadetler ve Kaza Namazı Defteri SQLite servisi.
// SQLite persistence service for daily 5-prayer tracking, extra prayers, and Qaza ledger.
public sealed class PrayerTrackingService(
    IDbContextFactory<SomniaDbContext> dbContextFactory,
    IPrayerAnalyticsCalculator analyticsCalculator) : IPrayerTrackingService
{
    private readonly IDbContextFactory<SomniaDbContext> dbContextFactory =
        dbContextFactory ?? throw new ArgumentNullException(nameof(dbContextFactory));
    private readonly IPrayerAnalyticsCalculator analyticsCalculator =
        analyticsCalculator ?? throw new ArgumentNullException(nameof(analyticsCalculator));

    public event Action? TrackingChanged;

    public async Task<PrayerTrackingOverview> GetOverviewAsync(
        DateOnly selectedDate,
        DateOnly? todayOverride = null,
        CancellationToken cancellationToken = default)
    {
        DateOnly today = todayOverride ?? DateOnly.FromDateTime(DateTime.Now);
        if (selectedDate > today)
        {
            selectedDate = today;
        }

        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        List<PrayerLogEntity> allLogs = await context.PrayerLogs
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        DateOnly[] extraDates = selectedDate == today ? [today] : [today, selectedDate];
        List<PrayerExtraLogEntity> extraLogs = await context.PrayerExtraLogs
            .AsNoTracking()
            .Where(log => extraDates.Contains(log.Date))
            .ToListAsync(cancellationToken);

        List<PrayerQazaEntity> qazaEntities = await context.PrayerQazaBalances
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        PrayerDaySummary selectedDaySummary = BuildDaySummary(
            selectedDate,
            allLogs.Where(l => l.Date == selectedDate),
            extraLogs.Where(e => e.Date == selectedDate));

        PrayerDaySummary todaySummary = selectedDate == today
            ? selectedDaySummary
            : BuildDaySummary(
                today,
                allLogs.Where(l => l.Date == today),
                extraLogs.Where(e => e.Date == today));

        PrayerDayLogSnapshot[] snapshots = allLogs
            .Select(l => new PrayerDayLogSnapshot(l.Date, l.PrayerSlot, l.Status, l.SunnahCompleted))
            .ToArray();

        PrayerAnalyticsSummary analytics = analyticsCalculator.Calculate(today, selectedDate, snapshots);
        PrayerQazaLedgerSummary qazaLedger = BuildQazaLedger(qazaEntities);

        return new PrayerTrackingOverview(
            today,
            selectedDate,
            selectedDaySummary,
            todaySummary,
            analytics,
            qazaLedger);
    }

    public async Task<PrayerDaySummary> GetDaySummaryAsync(
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        List<PrayerLogEntity> logs = await context.PrayerLogs
            .AsNoTracking()
            .Where(l => l.Date == date)
            .ToListAsync(cancellationToken);

        List<PrayerExtraLogEntity> extras = await context.PrayerExtraLogs
            .AsNoTracking()
            .Where(e => e.Date == date)
            .ToListAsync(cancellationToken);

        return BuildDaySummary(date, logs, extras);
    }

    public async Task<IReadOnlyList<PrayerDayLogSnapshot>> GetLogsInRangeAsync(
        DateOnly from,
        DateOnly through,
        CancellationToken cancellationToken = default)
    {
        if (through < from)
        {
            throw new ArgumentOutOfRangeException(nameof(through), "End date must not precede start date.");
        }

        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await context.PrayerLogs
            .AsNoTracking()
            .Where(l => l.Date >= from && l.Date <= through)
            .Select(l => new PrayerDayLogSnapshot(l.Date, l.PrayerSlot, l.Status, l.SunnahCompleted))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<PrayerCompletionStatus> TogglePrayerAsync(
        DateOnly date,
        DailyPrayerSlot slot,
        DateOnly? todayOverride = null,
        CancellationToken cancellationToken = default)
    {
        EnsureNotFuture(date, todayOverride);

        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        PrayerLogEntity? existing = await context.PrayerLogs
            .SingleOrDefaultAsync(l => l.Date == date && l.PrayerSlot == slot, cancellationToken);

        PrayerCompletionStatus nextStatus;
        if (existing is not null && PrayerTrackingMetadata.IsCompletedStatus(existing.Status))
        {
            context.PrayerLogs.Remove(existing);
            nextStatus = PrayerCompletionStatus.NotPrayed;
        }
        else if (existing is not null)
        {
            existing.Status = PrayerCompletionStatus.OnTime;
            existing.UpdatedAt = DateTime.UtcNow;
            nextStatus = PrayerCompletionStatus.OnTime;
        }
        else
        {
            context.PrayerLogs.Add(new PrayerLogEntity
            {
                Date = date,
                PrayerSlot = slot,
                Status = PrayerCompletionStatus.OnTime,
                SunnahCompleted = false,
                UpdatedAt = DateTime.UtcNow
            });
            nextStatus = PrayerCompletionStatus.OnTime;
        }

        await context.SaveChangesAsync(cancellationToken);
        TrackingChanged?.Invoke();
        return nextStatus;
    }

    public async Task SetPrayerStatusAsync(
        DateOnly date,
        DailyPrayerSlot slot,
        PrayerCompletionStatus status,
        bool? sunnahCompleted = null,
        DateOnly? todayOverride = null,
        CancellationToken cancellationToken = default)
    {
        EnsureNotFuture(date, todayOverride);

        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        PrayerLogEntity? existing = await context.PrayerLogs
            .SingleOrDefaultAsync(l => l.Date == date && l.PrayerSlot == slot, cancellationToken);

        if (status == PrayerCompletionStatus.NotPrayed)
        {
            if (existing is not null)
            {
                context.PrayerLogs.Remove(existing);
                await context.SaveChangesAsync(cancellationToken);
                TrackingChanged?.Invoke();
            }

            return;
        }

        bool resolvedSunnah = status == PrayerCompletionStatus.Excused
            ? false
            : sunnahCompleted ?? existing?.SunnahCompleted ?? false;

        if (existing is null)
        {
            context.PrayerLogs.Add(new PrayerLogEntity
            {
                Date = date,
                PrayerSlot = slot,
                Status = status,
                SunnahCompleted = resolvedSunnah,
                UpdatedAt = DateTime.UtcNow
            });
        }
        else
        {
            existing.Status = status;
            existing.SunnahCompleted = resolvedSunnah;
            existing.UpdatedAt = DateTime.UtcNow;
        }

        await context.SaveChangesAsync(cancellationToken);
        TrackingChanged?.Invoke();
    }

    public async Task ToggleSunnahAsync(
        DateOnly date,
        DailyPrayerSlot slot,
        DateOnly? todayOverride = null,
        CancellationToken cancellationToken = default)
    {
        EnsureNotFuture(date, todayOverride);

        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        PrayerLogEntity? existing = await context.PrayerLogs
            .SingleOrDefaultAsync(l => l.Date == date && l.PrayerSlot == slot, cancellationToken);

        if (existing is null)
        {
            // Sünnet işaretlendiğinde ilgili vakit otomatik Vaktinde olarak kaydedilir.
            // Marking Sunnah automatically marks the prayer slot as OnTime if not yet logged.
            context.PrayerLogs.Add(new PrayerLogEntity
            {
                Date = date,
                PrayerSlot = slot,
                Status = PrayerCompletionStatus.OnTime,
                SunnahCompleted = true,
                UpdatedAt = DateTime.UtcNow
            });
        }
        else if (!PrayerTrackingMetadata.IsCompletedStatus(existing.Status) ||
                 existing.Status == PrayerCompletionStatus.Excused)
        {
            existing.Status = PrayerCompletionStatus.OnTime;
            existing.SunnahCompleted = true;
            existing.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            existing.SunnahCompleted = !existing.SunnahCompleted;
            existing.UpdatedAt = DateTime.UtcNow;
        }

        await context.SaveChangesAsync(cancellationToken);
        TrackingChanged?.Invoke();
    }

    public async Task MarkAllPrayersAsync(
        DateOnly date,
        PrayerCompletionStatus status,
        DateOnly? todayOverride = null,
        CancellationToken cancellationToken = default)
    {
        EnsureNotFuture(date, todayOverride);

        if (status == PrayerCompletionStatus.NotPrayed)
        {
            await ClearDayAsync(date, cancellationToken);
            return;
        }

        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        List<PrayerLogEntity> existingList = await context.PrayerLogs
            .Where(l => l.Date == date)
            .ToListAsync(cancellationToken);
        Dictionary<DailyPrayerSlot, PrayerLogEntity> map = existingList.ToDictionary(l => l.PrayerSlot);
        DateTime utcNow = DateTime.UtcNow;

        foreach (DailyPrayerSlot slot in PrayerTrackingMetadata.AllDailySlots)
        {
            if (!map.TryGetValue(slot, out PrayerLogEntity? entity))
            {
                context.PrayerLogs.Add(new PrayerLogEntity
                {
                    Date = date,
                    PrayerSlot = slot,
                    Status = status,
                    SunnahCompleted = false,
                    UpdatedAt = utcNow
                });
            }
            else if (status == PrayerCompletionStatus.Excused)
            {
                entity.Status = PrayerCompletionStatus.Excused;
                entity.SunnahCompleted = false;
                entity.UpdatedAt = utcNow;
            }
            else if (!PrayerTrackingMetadata.IsCompletedStatus(entity.Status))
            {
                // Mevcut Cemaatle/Kaza gibi detaylı kayıtları ezmeden yalnızca eksik vakitleri doldur.
                // Fill only uncompleted slots so richer statuses like Congregation are preserved.
                entity.Status = status;
                entity.UpdatedAt = utcNow;
            }
        }

        await context.SaveChangesAsync(cancellationToken);
        TrackingChanged?.Invoke();
    }

    public async Task ClearDayAsync(
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        List<PrayerLogEntity> logs = await context.PrayerLogs
            .Where(l => l.Date == date)
            .ToListAsync(cancellationToken);
        List<PrayerExtraLogEntity> extras = await context.PrayerExtraLogs
            .Where(e => e.Date == date)
            .ToListAsync(cancellationToken);

        if (logs.Count == 0 && extras.Count == 0)
        {
            return;
        }

        context.PrayerLogs.RemoveRange(logs);
        context.PrayerExtraLogs.RemoveRange(extras);
        await context.SaveChangesAsync(cancellationToken);
        TrackingChanged?.Invoke();
    }

    public async Task<bool> ToggleExtraPrayerAsync(
        DateOnly date,
        ExtraPrayerKind kind,
        DateOnly? todayOverride = null,
        CancellationToken cancellationToken = default)
    {
        EnsureNotFuture(date, todayOverride);

        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        PrayerExtraLogEntity? existing = await context.PrayerExtraLogs
            .SingleOrDefaultAsync(e => e.Date == date && e.ExtraKind == kind, cancellationToken);

        bool completed;
        if (existing is not null)
        {
            context.PrayerExtraLogs.Remove(existing);
            completed = false;
        }
        else
        {
            context.PrayerExtraLogs.Add(new PrayerExtraLogEntity
            {
                Date = date,
                ExtraKind = kind,
                CompletedAt = DateTime.UtcNow
            });
            completed = true;
        }

        await context.SaveChangesAsync(cancellationToken);
        TrackingChanged?.Invoke();
        return completed;
    }

    public async Task<PrayerQazaLedgerSummary> GetQazaLedgerAsync(
        CancellationToken cancellationToken = default)
    {
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        List<PrayerQazaEntity> entities = await context.PrayerQazaBalances
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        return BuildQazaLedger(entities);
    }

    public async Task<PrayerQazaLedgerSummary> CompleteQazaAsync(
        QazaPrayerSlot slot,
        int count = 1,
        CancellationToken cancellationToken = default)
    {
        if (count <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(count), "Count must be greater than zero.");
        }

        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        PrayerQazaEntity entity = await GetOrCreateQazaEntityAsync(context, slot, cancellationToken);
        entity.RemainingCount = Math.Max(0, entity.RemainingCount - count);
        entity.CompletedCount += count;
        entity.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
        TrackingChanged?.Invoke();

        List<PrayerQazaEntity> all = await context.PrayerQazaBalances.AsNoTracking().ToListAsync(cancellationToken);
        return BuildQazaLedger(all);
    }

    public async Task<PrayerQazaLedgerSummary> AdjustQazaRemainingAsync(
        QazaPrayerSlot slot,
        int delta,
        CancellationToken cancellationToken = default)
    {
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        PrayerQazaEntity entity = await GetOrCreateQazaEntityAsync(context, slot, cancellationToken);
        entity.RemainingCount = Math.Max(0, entity.RemainingCount + delta);
        entity.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
        TrackingChanged?.Invoke();

        List<PrayerQazaEntity> all = await context.PrayerQazaBalances.AsNoTracking().ToListAsync(cancellationToken);
        return BuildQazaLedger(all);
    }

    public async Task<PrayerQazaLedgerSummary> SetQazaRemainingAsync(
        QazaPrayerSlot slot,
        int remainingCount,
        CancellationToken cancellationToken = default)
    {
        if (remainingCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(remainingCount), "Remaining count cannot be negative.");
        }

        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        PrayerQazaEntity entity = await GetOrCreateQazaEntityAsync(context, slot, cancellationToken);
        entity.RemainingCount = remainingCount;
        entity.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
        TrackingChanged?.Invoke();

        List<PrayerQazaEntity> all = await context.PrayerQazaBalances.AsNoTracking().ToListAsync(cancellationToken);
        return BuildQazaLedger(all);
    }

    public async Task<PrayerQazaLedgerSummary> AddBulkQazaDaysAsync(
        int days,
        CancellationToken cancellationToken = default)
    {
        if (days <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(days), "Days must be greater than zero.");
        }

        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        DateTime utcNow = DateTime.UtcNow;
        foreach (QazaPrayerSlot slot in PrayerTrackingMetadata.AllQazaSlots)
        {
            PrayerQazaEntity entity = await GetOrCreateQazaEntityAsync(context, slot, cancellationToken);
            entity.RemainingCount += days;
            entity.UpdatedAt = utcNow;
        }

        await context.SaveChangesAsync(cancellationToken);
        TrackingChanged?.Invoke();

        List<PrayerQazaEntity> all = await context.PrayerQazaBalances.AsNoTracking().ToListAsync(cancellationToken);
        return BuildQazaLedger(all);
    }

    private static async Task<PrayerQazaEntity> GetOrCreateQazaEntityAsync(
        SomniaDbContext context,
        QazaPrayerSlot slot,
        CancellationToken cancellationToken)
    {
        PrayerQazaEntity? entity = await context.PrayerQazaBalances
            .SingleOrDefaultAsync(q => q.PrayerSlot == slot, cancellationToken);
        if (entity is null)
        {
            entity = new PrayerQazaEntity
            {
                PrayerSlot = slot,
                RemainingCount = 0,
                CompletedCount = 0,
                UpdatedAt = DateTime.UtcNow
            };
            context.PrayerQazaBalances.Add(entity);
        }

        return entity;
    }

    private static PrayerDaySummary BuildDaySummary(
        DateOnly date,
        IEnumerable<PrayerLogEntity> logs,
        IEnumerable<PrayerExtraLogEntity> extraLogs)
    {
        Dictionary<DailyPrayerSlot, PrayerLogEntity> logMap = logs.ToDictionary(l => l.PrayerSlot);
        HashSet<ExtraPrayerKind> extraSet = extraLogs.Select(e => e.ExtraKind).ToHashSet();

        PrayerSlotRecord[] slots = PrayerTrackingMetadata.AllDailySlots
            .Select(slot => logMap.TryGetValue(slot, out PrayerLogEntity? entity)
                ? new PrayerSlotRecord(slot, entity.Status, entity.SunnahCompleted, entity.UpdatedAt)
                : new PrayerSlotRecord(slot, PrayerCompletionStatus.NotPrayed, false, null))
            .ToArray();

        PrayerExtraRecord[] extras = PrayerTrackingMetadata.AllExtraKinds
            .Select(kind => new PrayerExtraRecord(
                kind,
                PrayerTrackingMetadata.GetExtraDisplayName(kind),
                PrayerTrackingMetadata.GetExtraSubtitle(kind),
                extraSet.Contains(kind)))
            .ToArray();

        int completedCount = slots.Count(s => s.IsCompleted);
        int performedCount = slots.Count(s => s.IsPerformed);
        int onTimeCount = slots.Count(s => s.Status == PrayerCompletionStatus.OnTime);
        int congregationCount = slots.Count(s => s.Status == PrayerCompletionStatus.Congregation);
        int qazaCount = slots.Count(s => s.Status == PrayerCompletionStatus.Qaza);
        int excusedCount = slots.Count(s => s.Status == PrayerCompletionStatus.Excused);
        int sunnahCount = slots.Count(s => s.SunnahCompleted);

        return new PrayerDaySummary(
            date,
            slots,
            extras,
            completedCount,
            performedCount,
            onTimeCount,
            congregationCount,
            qazaCount,
            excusedCount,
            sunnahCount);
    }

    private static PrayerQazaLedgerSummary BuildQazaLedger(IEnumerable<PrayerQazaEntity> entities)
    {
        Dictionary<QazaPrayerSlot, PrayerQazaEntity> map = entities.ToDictionary(e => e.PrayerSlot);
        PrayerQazaSlotSummary[] slots = PrayerTrackingMetadata.AllQazaSlots
            .Select(slot => map.TryGetValue(slot, out PrayerQazaEntity? entity)
                ? new PrayerQazaSlotSummary(
                    slot,
                    PrayerTrackingMetadata.GetQazaDisplayName(slot),
                    Math.Max(0, entity.RemainingCount),
                    Math.Max(0, entity.CompletedCount))
                : new PrayerQazaSlotSummary(
                    slot,
                    PrayerTrackingMetadata.GetQazaDisplayName(slot),
                    0,
                    0))
            .ToArray();

        int totalRemaining = slots.Sum(s => s.RemainingCount);
        int totalCompleted = slots.Sum(s => s.CompletedCount);
        int estimatedDays = totalRemaining == 0 ? 0 : (int)Math.Ceiling(totalRemaining / 6.0);

        return new PrayerQazaLedgerSummary(slots, totalRemaining, totalCompleted, estimatedDays);
    }

    private static void EnsureNotFuture(DateOnly date, DateOnly? todayOverride)
    {
        DateOnly today = todayOverride ?? DateOnly.FromDateTime(DateTime.Now);
        if (date > today)
        {
            throw new ArgumentOutOfRangeException(
                nameof(date),
                "Gelecek tarihler için namaz kaydı oluşturulamaz.");
        }
    }
}
