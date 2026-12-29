// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using System.IO;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SomniaWPF.Somnia.Contracts;
using SomniaWPF.Somnia.Data;
using SomniaWPF.Somnia.Services;
using SomniaWPF.Somnia.ViewModels;
using Xunit;

namespace Somnia.Tests.Somnia;

// Outlook tarzı Takvim (aylık ızgara + yıl/ay seçici), To Do (açılır Tamamlandı) ve Namaz Takibi testleri.
// Tests for Outlook-style Calendar month grid + year picker, To Do collapsible Completed group, and Prayer month view.
public sealed class OutlookRedesignTests
{
    [Fact]
    public void CalendarGridCalculator_December2026_MatchesMondayFirstOutlookMonthLayout()
    {
        CalendarGridCalculator calculator = new();
        DateOnly today = new(2026, 12, 29);

        CalendarMonthGridBounds bounds = calculator.GetMonthGridBounds(2026, 12);

        Assert.Equal(new DateOnly(2026, 11, 30), bounds.GridStart);
        Assert.Equal(new DateOnly(2027, 1, 3), bounds.GridEnd);
        Assert.Equal(5, bounds.TotalWeeks);
        Assert.Equal("Kas 30", calculator.FormatGridCellDateLabel(new DateOnly(2026, 11, 30), 12));
        Assert.Equal("Ara 1", calculator.FormatGridCellDateLabel(new DateOnly(2026, 12, 1), 12));
        Assert.Equal("29", calculator.FormatGridCellDateLabel(today, 12));
        Assert.Equal("Oca 1", calculator.FormatGridCellDateLabel(new DateOnly(2027, 1, 1), 12));
        Assert.Equal("Aralık 2026", calculator.FormatMonthYearTitle(2026, 12));

        IReadOnlyList<MiniCalendarDayCell> miniDays = calculator.BuildMiniCalendarDays(
            2026,
            12,
            today,
            today,
            new HashSet<DateOnly> { today });
        Assert.Equal(42, miniDays.Count);
        MiniCalendarDayCell todayCell = Assert.Single(miniDays, c => c.IsToday);
        Assert.True(todayCell.IsSelected);
        Assert.True(todayCell.HasIndicator);

        IReadOnlyList<MiniCalendarMonthOption> months = calculator.BuildMonthPickerOptions(2027, 2027, 3, today);
        Assert.Equal(12, months.Count);
        Assert.Equal("Oca", months[0].ShortLabel);
        Assert.Equal("Mar", months[2].ShortLabel);
        Assert.True(months[2].IsCurrentDisplayMonth);
        Assert.Equal("Ara", months[11].ShortLabel);
    }

    [Fact]
    public async Task CalendarViewModel_SupportsMonthGridMiniYearPickerViewModesAndFilters()
    {
        using DatabaseWorkspace workspace = new();
        CalendarService service = new(workspace.CreateFactory());
        DateTime fixedNow = new(2026, 12, 29, 10, 0, 0);

        await service.CreateAsync(new CalendarEventDraft
        {
            Title = "Sprint Toplantısı",
            StartDate = new DateOnly(2026, 12, 29),
            StartTime = new TimeOnly(11, 0),
            Duration = TimeSpan.FromHours(1),
            EventType = "Meeting",
            Location = "Ofis"
        });
        await service.CreateAsync(new CalendarEventDraft
        {
            Title = "Derin Çalışma",
            StartDate = new DateOnly(2026, 12, 29),
            StartTime = new TimeOnly(14, 0),
            Duration = TimeSpan.FromHours(2),
            EventType = "FocusBlock",
            Location = "Ev"
        });

        CalendarViewModel vm = new(service, new CalendarGridCalculator(), () => fixedNow);
        await vm.LoadAsync();

        Assert.True(vm.IsMonthMode);
        Assert.Equal("Aralık 2026", vm.HeaderTitle);
        Assert.Equal(35, vm.MonthCells.Count);
        CalendarMonthCellItem dec29 = vm.MonthCells.Single(c => c.Date == new DateOnly(2026, 12, 29));
        Assert.True(dec29.IsToday);
        Assert.Equal(2, dec29.VisibleEvents.Count);

        // Tür filtresi (Toplantı gizlenince yalnızca Odak Bloğu görünmeli).
        // Event type filter: hiding meetings leaves only FocusBlock visible.
        vm.ShowMeetings = false;
        Assert.Single(vm.MonthCells.Single(c => c.Date == new DateOnly(2026, 12, 29)).VisibleEvents);

        // Sol mini takvim 12 ay seçiciye dönüp Mart 2027'ye geçebilmeli.
        // Mini calendar flips to 12-month picker and jumps cleanly to March 2027.
        vm.ToggleMiniMonthPickerCommand.Execute(null);
        Assert.True(vm.IsMiniMonthPickerOpen);
        await vm.MiniNextCommand.ExecuteAsync(null);
        Assert.Equal(2027, vm.MiniCalendarYear);
        MiniCalendarMonthOption march2027 = vm.MiniCalendarMonths.Single(m => m.Month == 3);
        await vm.SelectMiniMonthCommand.ExecuteAsync(march2027);
        Assert.False(vm.IsMiniMonthPickerOpen);
        Assert.Equal("Mart 2027", vm.HeaderTitle);

        // Çalışma Haftası (5 sütun) ve Gün (1 sütun) görünümleri.
        // WorkWeek (5 columns) and Day (1 column) view modes.
        await vm.SelectDisplayModeCommand.ExecuteAsync(CalendarDisplayMode.WorkWeek);
        Assert.Equal(5, vm.DayColumns.Count);
        await vm.SelectDisplayModeCommand.ExecuteAsync(CalendarDisplayMode.Day);
        Assert.Single(vm.DayColumns);
    }

    [Fact]
    public async Task TasksViewModel_MovesCheckedTasksIntoCollapsibleCompletedGroupAndPersistsCustomLists()
    {
        using DatabaseWorkspace workspace = new();
        TasksService service = new(workspace.CreateFactory());
        DateTime fixedNow = new(2026, 12, 29, 23, 55, 0);

        TasksViewModel vm = new(service, () => fixedNow);
        await vm.LoadAsync();

        // Özel liste "1" oluştur ve içine "gh" ile "asd" görevlerini ekle.
        // Create custom list "1" and add tasks "gh" and "asd".
        vm.NewListName = "1";
        await vm.CreateCustomListCommand.ExecuteAsync(null);
        Assert.Equal("1", vm.ActiveListTitle);
        Assert.Single(vm.CustomLists);

        vm.QuickTaskTitle = "gh";
        await vm.QuickAddTaskCommand.ExecuteAsync(null);
        vm.QuickTaskTitle = "asd";
        await vm.QuickAddTaskCommand.ExecuteAsync(null);

        Assert.Equal(2, vm.PendingTaskItems.Count);
        Assert.Empty(vm.CompletedTaskItems);
        Assert.False(vm.HasCompletedInActiveList);
        Assert.Equal(2, vm.CustomLists.Single(l => l.Name == "1").PendingCount);

        // "gh" görevini dairesel tikle tamamla -> "Tamamlandı 1" altına inmeli.
        // Check "gh" -> moves cleanly into collapsible "Completed 1" section.
        int ghId = vm.PendingTaskItems.Single(t => t.Title == "gh").Id;
        await vm.ToggleTaskCompletedCommand.ExecuteAsync(ghId);

        Assert.Single(vm.PendingTaskItems);
        Assert.Single(vm.CompletedTaskItems);
        Assert.True(vm.HasCompletedInActiveList);
        Assert.Equal(1, vm.ActiveCompletedCount);
        Assert.Equal(1, vm.CustomLists.Single(l => l.Name == "1").PendingCount);

        // "asd" görevini yıldızla (Önemli) ve tamamla -> "Tamamlandı 2".
        // Star "asd" (Important) and check it -> "Completed 2".
        int asdId = vm.PendingTaskItems.Single(t => t.Title == "asd").Id;
        await vm.ToggleTaskImportantCommand.ExecuteAsync(asdId);
        Assert.True(vm.PendingTaskItems.Single(t => t.Id == asdId).IsImportant);

        await vm.ToggleTaskCompletedCommand.ExecuteAsync(asdId);
        Assert.Empty(vm.PendingTaskItems);
        Assert.Equal(2, vm.CompletedTaskItems.Count);
        Assert.Equal(0, vm.CustomLists.Single(l => l.Name == "1").PendingCount);

        // Açılır Tamamlandı başlığı daraltılıp genişletilebilmeli.
        // Collapsible Completed section toggles expanded state.
        vm.ToggleCompletedSectionCommand.Execute(null);
        Assert.False(vm.IsCompletedSectionExpanded);

        // Özel liste silindiğinde görevler kaybolmadan genel Görevler listesinde kalmalı.
        // Deleting a custom list preserves its tasks inside AllTasks.
        await vm.DeleteCustomListCommand.ExecuteAsync("1");
        Assert.Empty(vm.CustomLists);
        Assert.Equal(2, vm.TotalCount);
    }

    [Fact]
    public async Task PrayerTimesViewModel_SplitsPendingVsCompletedAndBuildsMonthlyPrayerGrid()
    {
        using DatabaseWorkspace workspace = new();
        PrayerSettings settings = PrayerSettings.Default;
        PrayerTimesService timesService = new(
            new DiyanetPrayerTimesCalculator(),
            () => settings,
            updated => settings = updated);
        PrayerTrackingService trackingService = new(workspace.CreateFactory(), new PrayerAnalyticsCalculator());
        DateTime dec29 = new(2026, 12, 29, 15, 0, 0);

        using PrayerTimesViewModel vm = new(
            timesService,
            enableTimer: false,
            prayerTrackingService: trackingService,
            clock: () => dec29);

        await vm.LoadAsync();

        Assert.Equal(5, vm.PendingTrackingSlots.Count);
        Assert.Empty(vm.CompletedTrackingSlots);
        Assert.False(vm.HasCompletedPrayers);
        Assert.Equal("Aralık 2026", vm.MonthDisplayTitle);
        Assert.Equal(35, vm.PrayerMonthCells.Count);

        // Sabah ve Öğle tıklanınca "Kılındı 2" altına inmeli ve aylık takvimde 2/5 görünmeli.
        // Clicking Sabah and Ogle moves them into "Kılındı 2" and updates the month grid to 2/5.
        await vm.TogglePrayerSlotCommand.ExecuteAsync(DailyPrayerSlot.Sabah);
        await vm.SetPrayerSlotStatusCommand.ExecuteAsync("Ogle:Congregation");

        Assert.Equal(3, vm.PendingTrackingSlots.Count);
        Assert.Equal(2, vm.CompletedTrackingSlots.Count);
        Assert.True(vm.HasCompletedPrayers);

        PrayerMonthGridDayCell todayCell = vm.PrayerMonthCells.Single(c => c.Date == new DateOnly(2026, 12, 29));
        Assert.Equal(2, todayCell.CompletedCount);
        Assert.Equal("2/5", todayCell.CountLabel);
        Assert.Equal(PrayerCompletionStatus.OnTime, todayCell.Dots.Single(d => d.Slot == DailyPrayerSlot.Sabah).Status);
        Assert.Equal(PrayerCompletionStatus.Congregation, todayCell.Dots.Single(d => d.Slot == DailyPrayerSlot.Ogle).Status);

        // Mini takvim yıl/ay seçicisi çalışmalı. // Mini calendar year/month picker flips cleanly.
        vm.ToggleMiniMonthPickerCommand.Execute(null);
        Assert.True(vm.IsMiniMonthPickerOpen);
        Assert.Equal(12, vm.MiniCalendarMonths.Count);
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
