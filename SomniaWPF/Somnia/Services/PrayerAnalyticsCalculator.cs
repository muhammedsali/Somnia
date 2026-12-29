// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Globalization;
using SomniaWPF.Somnia.Contracts;
using SomniaWPF.Somnia.Services.Interfaces;

namespace SomniaWPF.Somnia.Services;

// Namaz seri, devamlılık, vakit bazlı başarı, 7 günlük matris ve 28 günlük ısı haritası hesaplayıcısı.
// Pure domain calculator for prayer streaks, consistency analytics, 7-day matrix, and 28-day heatmap.
public sealed class PrayerAnalyticsCalculator : IPrayerAnalyticsCalculator
{
    private const int RollingWindowDays = 30;
    private const int MatrixDays = 7;
    private const int HeatmapDays = 28;

    public PrayerAnalyticsSummary Calculate(
        DateOnly today,
        DateOnly selectedDate,
        IReadOnlyCollection<PrayerDayLogSnapshot> allLogs)
    {
        ArgumentNullException.ThrowIfNull(allLogs);

        // Gelecek tarihleri güvenlik amaçlı yok say ve gün bazlı hızlı erişim haritası oluştur.
        // Ignore any future-dated entries defensively and index logs by calendar date.
        Dictionary<DateOnly, Dictionary<DailyPrayerSlot, PrayerDayLogSnapshot>> logsByDate = [];
        foreach (PrayerDayLogSnapshot log in allLogs)
        {
            if (log.Date > today || !PrayerTrackingMetadata.IsCompletedStatus(log.Status))
            {
                continue;
            }

            if (!logsByDate.TryGetValue(log.Date, out Dictionary<DailyPrayerSlot, PrayerDayLogSnapshot>? dayMap))
            {
                dayMap = [];
                logsByDate[log.Date] = dayMap;
            }

            dayMap[log.Slot] = log;
        }

        // Tam günler: 5 vaktin tamamı işaretlenmiş (Vaktinde, Cemaatle, Kaza veya Mazeretli).
        // Complete days: all 5 daily prayers accounted for (OnTime, Congregation, Qaza, or Excused).
        HashSet<DateOnly> completeDays = logsByDate
            .Where(kvp => kvp.Value.Count >= PrayerTrackingMetadata.AllDailySlots.Count)
            .Select(kvp => kvp.Key)
            .ToHashSet();

        int currentStreak = CalculateCurrentStreak(today, completeDays);
        int bestStreak = Math.Max(currentStreak, CalculateBestStreak(completeDays));

        // Aktif analiz penceresi: ilk kayıt tarihinden bugüne, en fazla 30 gün.
        // Active analytics window: from earliest recorded day through today, capped at 30 days.
        DateOnly earliestAllowed = today.AddDays(-(RollingWindowDays - 1));
        DateOnly? earliestLoggedDate = logsByDate.Count > 0 ? logsByDate.Keys.Min() : null;

        int activeWindowDays = 0;
        int totalPerformed = 0;
        int totalEligible = 0;
        int totalCongregation = 0;
        int totalSunnah = 0;

        Dictionary<DailyPrayerSlot, SlotAccumulator> slotAccumulators = PrayerTrackingMetadata.AllDailySlots
            .ToDictionary(slot => slot, _ => new SlotAccumulator());

        if (earliestLoggedDate.HasValue)
        {
            DateOnly windowStart = earliestLoggedDate.Value < earliestAllowed
                ? earliestAllowed
                : earliestLoggedDate.Value;
            activeWindowDays = today.DayNumber - windowStart.DayNumber + 1;

            for (int offset = 0; offset < activeWindowDays; offset++)
            {
                DateOnly day = windowStart.AddDays(offset);
                logsByDate.TryGetValue(day, out Dictionary<DailyPrayerSlot, PrayerDayLogSnapshot>? dayMap);

                foreach (DailyPrayerSlot slot in PrayerTrackingMetadata.AllDailySlots)
                {
                    SlotAccumulator acc = slotAccumulators[slot];
                    PrayerDayLogSnapshot? entry = null;
                    dayMap?.TryGetValue(slot, out entry);
                    PrayerCompletionStatus status = entry?.Status ?? PrayerCompletionStatus.NotPrayed;

                    if (status == PrayerCompletionStatus.Excused)
                    {
                        // Mazeretli vakitler yüzde paydasından düşülür; kullanıcıyı cezalandırmaz.
                        // Excused prayers are excluded from the percentage denominator for compassionate tracking.
                        continue;
                    }

                    acc.EligibleDays++;
                    totalEligible++;

                    if (entry is not null && PrayerTrackingMetadata.IsPerformedStatus(status))
                    {
                        acc.PerformedCount++;
                        totalPerformed++;

                        switch (status)
                        {
                            case PrayerCompletionStatus.OnTime:
                                acc.OnTimeCount++;
                                break;
                            case PrayerCompletionStatus.Congregation:
                                acc.CongregationCount++;
                                totalCongregation++;
                                break;
                            case PrayerCompletionStatus.Qaza:
                                acc.QazaCount++;
                                break;
                        }

                        if (entry.SunnahCompleted)
                        {
                            acc.SunnahCount++;
                            totalSunnah++;
                        }
                    }
                }
            }
        }

        double windowCompletionPercent = totalEligible > 0
            ? Math.Round(totalPerformed * 100.0 / totalEligible, 1)
            : 0.0;
        double congregationRatePercent = totalPerformed > 0
            ? Math.Round(totalCongregation * 100.0 / totalPerformed, 1)
            : 0.0;

        PrayerSlotAnalytics[] slotStats = PrayerTrackingMetadata.AllDailySlots
            .Select(slot =>
            {
                SlotAccumulator acc = slotAccumulators[slot];
                double rate = acc.EligibleDays > 0
                    ? Math.Round(acc.PerformedCount * 100.0 / acc.EligibleDays, 1)
                    : 0.0;
                return new PrayerSlotAnalytics(
                    slot,
                    PrayerTrackingMetadata.GetDisplayName(slot),
                    acc.PerformedCount,
                    acc.EligibleDays,
                    acc.OnTimeCount,
                    acc.CongregationCount,
                    acc.QazaCount,
                    acc.SunnahCount,
                    rate);
            })
            .ToArray();

        (DailyPrayerSlot? strongest, DailyPrayerSlot? needsFocus, string insightMessage) =
            BuildInsights(slotStats, totalPerformed, activeWindowDays);

        (PrayerMatrixDayHeader[] sevenDayHeaders, PrayerMatrixRow[] sevenDayMatrix) =
            BuildSevenDayMatrix(today, selectedDate, logsByDate);

        PrayerHeatmapCell[] heatmap = BuildHeatmap(today, selectedDate, logsByDate);

        return new PrayerAnalyticsSummary(
            currentStreak,
            bestStreak,
            activeWindowDays,
            totalPerformed,
            totalEligible,
            windowCompletionPercent,
            totalCongregation,
            congregationRatePercent,
            totalSunnah,
            strongest,
            needsFocus,
            insightMessage,
            slotStats,
            sevenDayHeaders,
            sevenDayMatrix,
            heatmap);
    }

    // Bugün henüz tamamlanmadıysa dünkü aktif seriyi koruyarak seri hesaplar.
    // Computes current consecutive 5/5 streak while preserving yesterday's streak before today finishes.
    private static int CalculateCurrentStreak(DateOnly today, HashSet<DateOnly> completeDays)
    {
        DateOnly cursor = completeDays.Contains(today) ? today : today.AddDays(-1);
        int streak = 0;
        while (completeDays.Contains(cursor))
        {
            streak++;
            cursor = cursor.AddDays(-1);
        }

        return streak;
    }

    // Tüm geçmişteki en uzun ardışık tam gün serisini hesaplar.
    // Computes the longest consecutive 5/5 streak across the entire history.
    private static int CalculateBestStreak(HashSet<DateOnly> completeDays)
    {
        if (completeDays.Count == 0)
        {
            return 0;
        }

        DateOnly[] ordered = completeDays.OrderBy(d => d).ToArray();
        int best = 1;
        int current = 1;
        for (int i = 1; i < ordered.Length; i++)
        {
            if (ordered[i].DayNumber == ordered[i - 1].DayNumber + 1)
            {
                current++;
                if (current > best)
                {
                    best = current;
                }
            }
            else
            {
                current = 1;
            }
        }

        return best;
    }

    // Vakit bazlı güçlü yön ve nazik gelişim önerisi üretir.
    // Produces strongest/needs-focus prayer slots and a compassionate Turkish insight message.
    private static (DailyPrayerSlot? Strongest, DailyPrayerSlot? NeedsFocus, string Message) BuildInsights(
        PrayerSlotAnalytics[] slotStats,
        int totalPerformed,
        int activeWindowDays)
    {
        if (totalPerformed == 0 || activeWindowDays == 0)
        {
            return (
                null,
                null,
                "İlk namazını işaretlediğinde 30 günlük devamlılık analizin ve vakit bazlı önerilerin burada oluşacak.");
        }

        PrayerSlotAnalytics[] eligible = slotStats.Where(s => s.EligibleDays > 0).ToArray();
        if (eligible.Length == 0)
        {
            return (
                null,
                null,
                "Mazeretli günlerin seri puanını koruyacak şekilde kaydedildi.");
        }

        PrayerSlotAnalytics strongest = eligible
            .OrderByDescending(s => s.CompletionRatePercent)
            .ThenByDescending(s => s.CongregationCount)
            .ThenBy(s => (int)s.Slot)
            .First();

        PrayerSlotAnalytics weakest = eligible
            .OrderBy(s => s.CompletionRatePercent)
            .ThenBy(s => s.PerformedCount)
            .ThenBy(s => (int)s.Slot)
            .First();

        if (strongest.Slot == weakest.Slot || Math.Abs(strongest.CompletionRatePercent - weakest.CompletionRatePercent) < 0.1)
        {
            return strongest.CompletionRatePercent >= 99.9
                ? (strongest.Slot, null, $"Maşallah! Son {activeWindowDays} günde tüm vakitlerde eksiksiz bir düzen yakaladın.")
                : (strongest.Slot, null, $"Tüm vakitlerde dengeli bir ritimdesin ({strongest.RateLabel}).");
        }

        string message =
            $"En düzenli vaktin: {strongest.DisplayName} ({strongest.RateLabel}). " +
            $"Biraz daha özen gösterebileceğin vakit: {weakest.DisplayName} ({weakest.RateLabel}).";

        return (strongest.Slot, weakest.Slot, message);
    }

    // Son 7 gün x 5 vakit ritim matrisini oluşturur.
    // Builds the 7-day × 5-prayer rhythm matrix and day column headers.
    private static (PrayerMatrixDayHeader[] Headers, PrayerMatrixRow[] Rows) BuildSevenDayMatrix(
        DateOnly today,
        DateOnly selectedDate,
        Dictionary<DateOnly, Dictionary<DailyPrayerSlot, PrayerDayLogSnapshot>> logsByDate)
    {
        DateOnly weekStart = today.AddDays(-(MatrixDays - 1));
        DateOnly[] days = Enumerable.Range(0, MatrixDays)
            .Select(offset => weekStart.AddDays(offset))
            .ToArray();

        PrayerMatrixDayHeader[] headers = days
            .Select(day =>
            {
                int completed = logsByDate.TryGetValue(day, out var map) ? map.Count : 0;
                string shortDay = SomniaFormatters.TurkishCulture.DateTimeFormat.GetAbbreviatedDayName(day.DayOfWeek);
                string dayNumber = day.Day.ToString(CultureInfo.InvariantCulture);
                return new PrayerMatrixDayHeader(
                    day,
                    shortDay,
                    dayNumber,
                    day == today,
                    day == selectedDate,
                    completed);
            })
            .ToArray();

        PrayerMatrixRow[] rows = PrayerTrackingMetadata.AllDailySlots
            .Select(slot =>
            {
                PrayerMatrixCell[] cells = days
                    .Select(day =>
                    {
                        PrayerDayLogSnapshot? entry = null;
                        if (logsByDate.TryGetValue(day, out var map))
                        {
                            map.TryGetValue(slot, out entry);
                        }

                        return new PrayerMatrixCell(
                            day,
                            slot,
                            entry?.Status ?? PrayerCompletionStatus.NotPrayed,
                            entry?.SunnahCompleted ?? false,
                            day == today,
                            day == selectedDate);
                    })
                    .ToArray();

                return new PrayerMatrixRow(slot, PrayerTrackingMetadata.GetDisplayName(slot), cells);
            })
            .ToArray();

        return (headers, rows);
    }

    // Son 28 günün 4x7 devamlılık ısı haritasını üretir.
    // Generates the 28-day (4×7) consistency heatmap tiles.
    private static PrayerHeatmapCell[] BuildHeatmap(
        DateOnly today,
        DateOnly selectedDate,
        Dictionary<DateOnly, Dictionary<DailyPrayerSlot, PrayerDayLogSnapshot>> logsByDate)
    {
        DateOnly start = today.AddDays(-(HeatmapDays - 1));
        PrayerHeatmapCell[] cells = new PrayerHeatmapCell[HeatmapDays];

        for (int i = 0; i < HeatmapDays; i++)
        {
            DateOnly day = start.AddDays(i);
            int completed = 0;
            int excused = 0;

            if (logsByDate.TryGetValue(day, out Dictionary<DailyPrayerSlot, PrayerDayLogSnapshot>? dayMap))
            {
                completed = dayMap.Count;
                excused = dayMap.Values.Count(v => v.Status == PrayerCompletionStatus.Excused);
            }

            bool isExcusedDay = excused > 0 && excused == completed;
            int intensity = completed switch
            {
                0 => 0,
                <= 2 => 1,
                <= 4 => 2,
                _ => 3
            };

            string dateLabel = SomniaFormatters.FormatShortDate(day);
            string tooltip = isExcusedDay
                ? $"{dateLabel} • Mazeretli ({excused}/5)"
                : $"{dateLabel} • {completed}/5 vakit";

            cells[i] = new PrayerHeatmapCell(
                day,
                day.Day.ToString(CultureInfo.InvariantCulture),
                tooltip,
                completed,
                intensity,
                day == today,
                day == selectedDate,
                isExcusedDay);
        }

        return cells;
    }

    private sealed class SlotAccumulator
    {
        public int EligibleDays { get; set; }
        public int PerformedCount { get; set; }
        public int OnTimeCount { get; set; }
        public int CongregationCount { get; set; }
        public int QazaCount { get; set; }
        public int SunnahCount { get; set; }
    }
}
