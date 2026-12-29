// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using SomniaWPF.Somnia.Contracts;

namespace SomniaWPF.Somnia.Services.Interfaces;

// Namaz seri, devamlılık oranı, 7 günlük matris ve 28 günlük ısı haritası hesaplama sözleşmesi.
// Pure domain contract computing prayer streaks, consistency rates, 7-day matrix, and 28-day heatmap.
public interface IPrayerAnalyticsCalculator
{
    PrayerAnalyticsSummary Calculate(
        DateOnly today,
        DateOnly selectedDate,
        IReadOnlyCollection<PrayerDayLogSnapshot> allLogs);
}
