// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using SomniaWPF.Somnia.Contracts;

namespace SomniaWPF.Somnia.Services.Interfaces;

// Günlük 5 vakit namaz takibi, ek ibadetler ve kaza defteri veritabanı servis sözleşmesi.
// Persistence service contract for daily 5-prayer tracking, extra prayers, and the Qaza ledger.
public interface IPrayerTrackingService
{
    // Herhangi bir namaz veya kaza kaydı değiştiğinde dinleyicileri (Ana Sayfa vb.) bilgilendirir.
    // Broadcasts updates whenever any prayer log or Qaza count changes.
    event Action? TrackingChanged;

    Task<PrayerTrackingOverview> GetOverviewAsync(
        DateOnly selectedDate,
        DateOnly? todayOverride = null,
        CancellationToken cancellationToken = default);

    Task<PrayerDaySummary> GetDaySummaryAsync(
        DateOnly date,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PrayerDayLogSnapshot>> GetLogsInRangeAsync(
        DateOnly from,
        DateOnly through,
        CancellationToken cancellationToken = default);

    Task<PrayerCompletionStatus> TogglePrayerAsync(
        DateOnly date,
        DailyPrayerSlot slot,
        DateOnly? todayOverride = null,
        CancellationToken cancellationToken = default);

    Task SetPrayerStatusAsync(
        DateOnly date,
        DailyPrayerSlot slot,
        PrayerCompletionStatus status,
        bool? sunnahCompleted = null,
        DateOnly? todayOverride = null,
        CancellationToken cancellationToken = default);

    Task ToggleSunnahAsync(
        DateOnly date,
        DailyPrayerSlot slot,
        DateOnly? todayOverride = null,
        CancellationToken cancellationToken = default);

    Task MarkAllPrayersAsync(
        DateOnly date,
        PrayerCompletionStatus status,
        DateOnly? todayOverride = null,
        CancellationToken cancellationToken = default);

    Task ClearDayAsync(
        DateOnly date,
        CancellationToken cancellationToken = default);

    Task<bool> ToggleExtraPrayerAsync(
        DateOnly date,
        ExtraPrayerKind kind,
        DateOnly? todayOverride = null,
        CancellationToken cancellationToken = default);

    Task<PrayerQazaLedgerSummary> GetQazaLedgerAsync(
        CancellationToken cancellationToken = default);

    Task<PrayerQazaLedgerSummary> CompleteQazaAsync(
        QazaPrayerSlot slot,
        int count = 1,
        CancellationToken cancellationToken = default);

    Task<PrayerQazaLedgerSummary> AdjustQazaRemainingAsync(
        QazaPrayerSlot slot,
        int delta,
        CancellationToken cancellationToken = default);

    Task<PrayerQazaLedgerSummary> SetQazaRemainingAsync(
        QazaPrayerSlot slot,
        int remainingCount,
        CancellationToken cancellationToken = default);

    Task<PrayerQazaLedgerSummary> AddBulkQazaDaysAsync(
        int days,
        CancellationToken cancellationToken = default);
}
