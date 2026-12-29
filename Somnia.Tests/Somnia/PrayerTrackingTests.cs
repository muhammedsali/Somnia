// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using System.IO;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SomniaWPF.Somnia.Contracts;
using SomniaWPF.Somnia.Data;
using SomniaWPF.Somnia.Services;
using Xunit;

namespace Somnia.Tests.Somnia;

// Namaz Takibi analitik hesaplayıcı, SQLite kayıt servisi ve Kaza Defteri birim/entegrasyon testleri.
// Unit and integration tests for Prayer Analytics Calculator, SQLite Prayer Tracking Service, and Qaza Ledger.
public sealed class PrayerTrackingTests
{
    [Fact]
    public void AnalyticsCalculator_EmptyLogs_ReturnsZeroStreaksAndCalmGuidance()
    {
        PrayerAnalyticsCalculator calculator = new();
        DateOnly today = new(2026, 12, 29);

        PrayerAnalyticsSummary summary = calculator.Calculate(today, today, []);

        Assert.Equal(0, summary.CurrentStreakDays);
        Assert.Equal(0, summary.BestStreakDays);
        Assert.Equal(0, summary.TotalPerformedInWindow);
        Assert.Equal(0.0, summary.WindowCompletionPercent);
        Assert.Equal(5, summary.SlotStats.Count);
        Assert.Equal(7, summary.LastSevenDayHeaders.Count);
        Assert.Equal(5, summary.LastSevenDayMatrix.Count);
        Assert.Equal(28, summary.Last28DayHeatmap.Count);
        Assert.Null(summary.StrongestSlot);
        Assert.Null(summary.NeedsFocusSlot);
        Assert.False(string.IsNullOrWhiteSpace(summary.InsightMessage));
    }

    [Fact]
    public void AnalyticsCalculator_PreservesStreakBeforeTodayCompletesAndHonorsExcusedGrace()
    {
        PrayerAnalyticsCalculator calculator = new();
        DateOnly today = new(2026, 12, 29);

        // 3 gün önce (5/5 Vaktinde), 2 gün önce (5/5 Mazeretli), dün (5/5 Vaktinde + Cemaatle), bugün henüz 1/5.
        // 3 days ago (5/5 OnTime), 2 days ago (5/5 Excused), yesterday (5/5 OnTime/Congregation), today 1/5 so far.
        List<PrayerDayLogSnapshot> logs = [];
        AddFullDay(logs, today.AddDays(-3), PrayerCompletionStatus.OnTime);
        AddFullDay(logs, today.AddDays(-2), PrayerCompletionStatus.Excused);
        AddFullDay(logs, today.AddDays(-1), PrayerCompletionStatus.Congregation);
        logs.Add(new PrayerDayLogSnapshot(today, DailyPrayerSlot.Sabah, PrayerCompletionStatus.OnTime, true));

        PrayerAnalyticsSummary summary = calculator.Calculate(today, today, logs);

        // Bugün henüz bitmediği için dünkü 3 günlük seri korunmalı ve mazeretli gün seriyi kırmamalı.
        // Yesterday's 3-day streak must stay intact before today finishes, and excused day preserves the streak.
        Assert.Equal(3, summary.CurrentStreakDays);
        Assert.Equal(3, summary.BestStreakDays);
        // Mazeretli günün 5 vakti paydadan düşülmeli: aktif pencere 4 gün (20 vakit - 5 mazeret = 15 geçerli), 11 eda.
        // Excused slots are excluded from denominator: 4 active days (20 - 5 excused = 15 eligible), 11 performed.
        Assert.Equal(4, summary.ActiveWindowDays);
        Assert.Equal(11, summary.TotalPerformedInWindow);
        Assert.Equal(15, summary.TotalEligibleInWindow);
        Assert.Equal(5, summary.CongregationCountInWindow);
        Assert.True(summary.Last28DayHeatmap.Single(c => c.Date == today.AddDays(-2)).IsExcusedDay);
    }

    [Fact]
    public void AnalyticsCalculator_ComputesBestStreakAndStrongestVsNeedsFocusSlot()
    {
        PrayerAnalyticsCalculator calculator = new();
        DateOnly today = new(2026, 12, 29);

        List<PrayerDayLogSnapshot> logs = [];
        // Eski 4 günlük seri (10..7 gün önce). // Historical 4-day streak (10..7 days ago).
        for (int offset = 10; offset >= 7; offset--)
        {
            AddFullDay(logs, today.AddDays(-offset), PrayerCompletionStatus.OnTime);
        }

        // Son 3 günde Öğle hep kılındı, Sabah hiç kılınmadı. // Last 3 days: Ogle always prayed, Sabah missed.
        for (int offset = 2; offset >= 0; offset--)
        {
            DateOnly day = today.AddDays(-offset);
            logs.Add(new PrayerDayLogSnapshot(day, DailyPrayerSlot.Ogle, PrayerCompletionStatus.Congregation, true));
            logs.Add(new PrayerDayLogSnapshot(day, DailyPrayerSlot.Ikindi, PrayerCompletionStatus.OnTime, false));
            logs.Add(new PrayerDayLogSnapshot(day, DailyPrayerSlot.Aksam, PrayerCompletionStatus.OnTime, false));
            logs.Add(new PrayerDayLogSnapshot(day, DailyPrayerSlot.Yatsi, PrayerCompletionStatus.Qaza, false));
        }

        PrayerAnalyticsSummary summary = calculator.Calculate(today, today, logs);

        Assert.Equal(0, summary.CurrentStreakDays);
        Assert.Equal(4, summary.BestStreakDays);
        Assert.Equal(DailyPrayerSlot.Ogle, summary.StrongestSlot);
        Assert.Equal(DailyPrayerSlot.Sabah, summary.NeedsFocusSlot);
        Assert.Contains("Öğle", summary.InsightMessage, StringComparison.Ordinal);
        Assert.Contains("Sabah", summary.InsightMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PrayerTrackingService_TogglesStatusSunnahExtrasAndPersistsAcrossReopen()
    {
        using DatabaseWorkspace workspace = new();
        PrayerTrackingService service = new(workspace.CreateFactory(), new PrayerAnalyticsCalculator());
        DateOnly today = new(2026, 12, 29);

        int changeEvents = 0;
        service.TrackingChanged += () => changeEvents++;

        // Tek tıkla Sabah -> Vaktinde, tekrar tek tıkla -> Kılınmadı.
        // Single-click toggle: Sabah -> OnTime, second click -> NotPrayed.
        PrayerCompletionStatus firstToggle = await service.TogglePrayerAsync(today, DailyPrayerSlot.Sabah, today);
        Assert.Equal(PrayerCompletionStatus.OnTime, firstToggle);

        PrayerCompletionStatus secondToggle = await service.TogglePrayerAsync(today, DailyPrayerSlot.Sabah, today);
        Assert.Equal(PrayerCompletionStatus.NotPrayed, secondToggle);

        // Cemaatle Öğle + Sünnet, Kaza İkindi, Vitir ve Teheccüd işaretle.
        // Mark Ogle in congregation + Sunnah, Ikindi as Qaza, plus Vitir and Tahajjud extras.
        await service.SetPrayerStatusAsync(today, DailyPrayerSlot.Ogle, PrayerCompletionStatus.Congregation, sunnahCompleted: true, todayOverride: today);
        await service.SetPrayerStatusAsync(today, DailyPrayerSlot.Ikindi, PrayerCompletionStatus.Qaza, todayOverride: today);
        await service.ToggleSunnahAsync(today, DailyPrayerSlot.Aksam, today); // Farz da otomatik Vaktinde olmalı. // Auto-marks fard OnTime.
        bool vitirOn = await service.ToggleExtraPrayerAsync(today, ExtraPrayerKind.Vitir, today);
        Assert.True(vitirOn);
        Assert.True(changeEvents >= 5);

        // Veritabanını yeniden açarak kalıcılığı doğrula. // Reopen database to prove SQLite persistence.
        PrayerTrackingService reopened = new(workspace.CreateFactory(), new PrayerAnalyticsCalculator());
        PrayerTrackingOverview overview = await reopened.GetOverviewAsync(today, today);

        Assert.Equal(3, overview.SelectedDay.CompletedCount);
        Assert.Equal(1, overview.SelectedDay.CongregationCount);
        Assert.Equal(1, overview.SelectedDay.QazaCount);
        Assert.Equal(1, overview.SelectedDay.OnTimeCount);
        Assert.Equal(2, overview.SelectedDay.SunnahCount);

        PrayerSlotRecord ogle = overview.SelectedDay.Slots.Single(s => s.Slot == DailyPrayerSlot.Ogle);
        Assert.Equal(PrayerCompletionStatus.Congregation, ogle.Status);
        Assert.True(ogle.SunnahCompleted);

        PrayerSlotRecord aksam = overview.SelectedDay.Slots.Single(s => s.Slot == DailyPrayerSlot.Aksam);
        Assert.Equal(PrayerCompletionStatus.OnTime, aksam.Status);
        Assert.True(aksam.SunnahCompleted);

        PrayerExtraRecord vitir = overview.SelectedDay.Extras.Single(e => e.Kind == ExtraPrayerKind.Vitir);
        Assert.True(vitir.IsCompleted);
    }

    [Fact]
    public async Task PrayerTrackingService_MarkAllPreservesCongregationAndRejectsFutureDates()
    {
        using DatabaseWorkspace workspace = new();
        PrayerTrackingService service = new(workspace.CreateFactory(), new PrayerAnalyticsCalculator());
        DateOnly today = new(2026, 12, 29);

        await service.SetPrayerStatusAsync(today, DailyPrayerSlot.Sabah, PrayerCompletionStatus.Congregation, todayOverride: today);
        await service.MarkAllPrayersAsync(today, PrayerCompletionStatus.OnTime, today);

        PrayerDaySummary day = await service.GetDaySummaryAsync(today);
        Assert.Equal(5, day.CompletedCount);
        Assert.Equal(PrayerCompletionStatus.Congregation, day.Slots.Single(s => s.Slot == DailyPrayerSlot.Sabah).Status);
        Assert.Equal(4, day.OnTimeCount);

        // Gelecek güne kayıt engellenmeli. // Future date logging must be rejected.
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            service.TogglePrayerAsync(today.AddDays(1), DailyPrayerSlot.Sabah, today));

        await service.ClearDayAsync(today);
        PrayerDaySummary cleared = await service.GetDaySummaryAsync(today);
        Assert.Equal(0, cleared.CompletedCount);
    }

    [Fact]
    public async Task PrayerTrackingService_QazaLedgerSupportsBulkAddAdjustAndCompletion()
    {
        using DatabaseWorkspace workspace = new();
        PrayerTrackingService service = new(workspace.CreateFactory(), new PrayerAnalyticsCalculator());

        // 10 günlük kaza borcu ekle (6 vakit x 10 = 60 toplam). // Add 10 days of missed prayers (6 slots x 10 = 60).
        PrayerQazaLedgerSummary afterBulk = await service.AddBulkQazaDaysAsync(10);
        Assert.Equal(60, afterBulk.TotalRemaining);
        Assert.Equal(0, afterBulk.TotalCompleted);
        Assert.Equal(10, afterBulk.EstimatedDaysAtOneDayPerDay);
        Assert.All(afterBulk.Slots, slot => Assert.Equal(10, slot.RemainingCount));

        // 3 Sabah kazası kılındı olarak düş. // Mark 3 Sabah Qaza prayers completed.
        PrayerQazaLedgerSummary afterComplete = await service.CompleteQazaAsync(QazaPrayerSlot.Sabah, 3);
        PrayerQazaSlotSummary sabah = afterComplete.Slots.Single(s => s.Slot == QazaPrayerSlot.Sabah);
        Assert.Equal(7, sabah.RemainingCount);
        Assert.Equal(3, sabah.CompletedCount);
        Assert.Equal(57, afterComplete.TotalRemaining);
        Assert.Equal(3, afterComplete.TotalCompleted);

        // Negatif düzeltme sıfırın altına inmemeli. // Negative adjustments must clamp at zero.
        PrayerQazaLedgerSummary afterClamp = await service.AdjustQazaRemainingAsync(QazaPrayerSlot.Vitir, -99);
        Assert.Equal(0, afterClamp.Slots.Single(s => s.Slot == QazaPrayerSlot.Vitir).RemainingCount);

        PrayerQazaLedgerSummary afterSet = await service.SetQazaRemainingAsync(QazaPrayerSlot.Ogle, 25);
        Assert.Equal(25, afterSet.Slots.Single(s => s.Slot == QazaPrayerSlot.Ogle).RemainingCount);
    }

    [Fact]
    public async Task PrayerTimesViewModel_LoadsTrackingTabsTogglesSlotsAndCalculatesBulkQaza()
    {
        using DatabaseWorkspace workspace = new();
        PrayerSettings settings = PrayerSettings.Default;
        PrayerTimesService timesService = new(
            new DiyanetPrayerTimesCalculator(),
            () => settings,
            updated => settings = updated);
        PrayerTrackingService trackingService = new(workspace.CreateFactory(), new PrayerAnalyticsCalculator());

        // 25 Aralık 2026 Cuma günü — Öğle vaktinde Cuma rozeti görünmeli.
        // Dec 25, 2026 is a Friday — Ogle slot must expose the Friday badge.
        DateTime fridayNoon = new(2026, 12, 25, 13, 30, 0);
        using SomniaWPF.Somnia.ViewModels.PrayerTimesViewModel vm = new(
            timesService,
            enableTimer: false,
            prayerTrackingService: trackingService,
            clock: () => fridayNoon);

        await vm.LoadAsync();

        Assert.Equal(SomniaWPF.Somnia.ViewModels.PrayerPageTab.Tracking, vm.ActiveTab);
        Assert.Equal(5, vm.TrackingSlots.Count);
        Assert.Equal(4, vm.ExtraPrayers.Count);
        Assert.Equal(6, vm.QazaItems.Count);
        Assert.True(vm.TrackingSlots.Single(s => s.Slot == DailyPrayerSlot.Ogle).IsFridayDhuhr);
        Assert.Contains("İmsak", vm.TrackingSlots.Single(s => s.Slot == DailyPrayerSlot.Sabah).TimeWindowText, StringComparison.Ordinal);
        Assert.False(vm.CanGoNextDay);

        // Sabah tek tıkla Vaktinde -> Öğle Cemaatle -> tekrar Cemaatle ile kaldır.
        // Toggle Sabah OnTime -> set Ogle Congregation -> toggle Ogle Congregation back off.
        await vm.TogglePrayerSlotCommand.ExecuteAsync(DailyPrayerSlot.Sabah);
        Assert.Equal(1, vm.TodayCompletedCount);
        Assert.True(vm.TrackingSlots.Single(s => s.Slot == DailyPrayerSlot.Sabah).IsOnTime);

        await vm.SetPrayerSlotStatusCommand.ExecuteAsync("Ogle:Congregation");
        Assert.Equal(2, vm.TodayCompletedCount);
        Assert.True(vm.TrackingSlots.Single(s => s.Slot == DailyPrayerSlot.Ogle).IsCongregation);

        await vm.SetPrayerSlotStatusCommand.ExecuteAsync("Ogle:Congregation");
        Assert.Equal(1, vm.TodayCompletedCount);
        Assert.True(vm.TrackingSlots.Single(s => s.Slot == DailyPrayerSlot.Ogle).IsNotPrayed);

        // Önceki güne geç ve tümünü işaretle. // Navigate to yesterday and mark all OnTime.
        await vm.PreviousDayCommand.ExecuteAsync(null);
        Assert.True(vm.CanGoNextDay);
        Assert.False(vm.IsSelectedDateToday);
        await vm.MarkAllOnTimeCommand.ExecuteAsync(null);
        Assert.Equal(5, vm.SelectedDayCompletedCount);
        Assert.Equal(1, vm.CurrentStreakDays);

        // Kaza hesaplayıcıyla 1 ay (30 gün) ekle ve 1 Sabah kazası düş.
        // Add 1 month (30 days) via bulk Qaza calculator and complete 1 Sabah Qaza.
        vm.BulkQazaMonthsText = "1";
        await vm.AddBulkQazaCommand.ExecuteAsync(null);
        Assert.Equal(180, vm.TotalQazaRemaining);

        await vm.CompleteQazaCommand.ExecuteAsync(QazaPrayerSlot.Sabah);
        Assert.Equal(179, vm.TotalQazaRemaining);
        Assert.Equal(1, vm.TotalQazaCompleted);
    }

    [Fact]
    public async Task OrbitViewModel_ExposesQuickFivePrayerStripAndSyncsHomeToggle()
    {
        using DatabaseWorkspace workspace = new();
        var factory = workspace.CreateFactory();
        PrayerSettings settings = PrayerSettings.Default;
        PrayerTimesService timesService = new(
            new DiyanetPrayerTimesCalculator(),
            () => settings,
            updated => settings = updated);
        PrayerTrackingService trackingService = new(factory, new PrayerAnalyticsCalculator());
        DateTime now = new(2026, 12, 29, 14, 0, 0);

        using SomniaWPF.Somnia.ViewModels.OrbitViewModel orbitVm = new(
            new OrbitService(factory),
            new NotesService(factory),
            new FinanceService(factory),
            new WaterService(factory),
            new TasksService(factory),
            new CalendarService(factory),
            clock: () => now,
            prayerTimesService: timesService,
            prayerTrackingService: trackingService);

        await orbitVm.RefreshAsync();

        Assert.True(orbitVm.ShowHomePrayerBar);
        Assert.Equal(5, orbitVm.TodayPrayerChips.Count);
        Assert.Equal("0 / 5", orbitVm.TodayPrayerProgressLabel);

        await orbitVm.ToggleHomePrayerCommand.ExecuteAsync(DailyPrayerSlot.Sabah);
        await orbitVm.ToggleHomePrayerCommand.ExecuteAsync(DailyPrayerSlot.Ogle);

        Assert.Equal(2, orbitVm.TodayPrayersCompleted);
        Assert.Equal("2 / 5", orbitVm.TodayPrayerProgressLabel);
        Assert.Contains("2/5 kılındı", orbitVm.PrayerLiveStatus, StringComparison.Ordinal);
        Assert.True(orbitVm.TodayPrayerChips.Single(c => c.Slot == DailyPrayerSlot.Sabah).IsCompleted);
        Assert.True(orbitVm.TodayPrayerChips.Single(c => c.Slot == DailyPrayerSlot.Ogle).IsCompleted);
    }

    private static void AddFullDay(
        List<PrayerDayLogSnapshot> logs,
        DateOnly date,
        PrayerCompletionStatus status)
    {
        foreach (DailyPrayerSlot slot in PrayerTrackingMetadata.AllDailySlots)
        {
            logs.Add(new PrayerDayLogSnapshot(date, slot, status, false));
        }
    }

    private sealed class DatabaseWorkspace : IDisposable
    {
        public DatabaseWorkspace()
        {
            DirectoryPath = Path.Combine(
                Environment.CurrentDirectory,
                ".somnia-test-data",
                Guid.NewGuid().ToString("N"));
            DatabasePath = Path.Combine(DirectoryPath, "somnia.db");
            Directory.CreateDirectory(DirectoryPath);
            new SomniaDatabaseInitializer(
                    SomniaDatabase.CreateFactory(DatabasePath),
                    new SomniaBackupService(DatabasePath))
                .InitializeAsync()
                .GetAwaiter()
                .GetResult();
        }

        private string DirectoryPath { get; }

        private string DatabasePath { get; }

        public IDbContextFactory<SomniaDbContext> CreateFactory() =>
            SomniaDatabase.CreateFactory(DatabasePath);

        public void Dispose()
        {
            SqliteConnection.ClearAllPools();
            if (Directory.Exists(DirectoryPath))
            {
                Directory.Delete(DirectoryPath, recursive: true);
            }
        }
    }
}
