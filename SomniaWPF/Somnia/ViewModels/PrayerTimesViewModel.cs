// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Globalization;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SomniaWPF.Somnia.Contracts;
using SomniaWPF.Somnia.Services.Interfaces;
using Wpf.Ui.Controls;

namespace SomniaWPF.Somnia.ViewModels;

// Bildirim hatırlatma süresi seçim öğesi. // Notification lead-time selector option.
public sealed record PrayerNotifyLeadOption(int Minutes, string Label);

// Günlük 6 vakit kartı için arayüz modeli. // UI display card model for each of the 6 daily prayer times.
public sealed record PrayerCardItem(
    PrayerName Name,
    string DisplayName,
    string FormattedTime,
    SymbolRegular IconSymbol,
    string StatusLabel,
    string Subtitle,
    bool IsCurrent,
    bool IsNext,
    bool IsPassed);

// 7 günlük namaz vakti takvim satırı. // Row display model for the 7-day prayer schedule table.
public sealed record PrayerWeeklyRow(
    string DayLabel,
    bool IsToday,
    string Fajr,
    string Sunrise,
    string Dhuhr,
    string Asr,
    string Maghrib,
    string Isha);

// Ezan Vakitleri ve 5 Vakit Namaz Takibi sayfasının ViewModel katmanı.
// ViewModel layer for Prayer Times, Daily 5-Prayer Tracking, Analytics, and Qaza Ledger.
public partial class PrayerTimesViewModel : ObservableObject, IDisposable
{
    private static readonly CultureInfo TurkishCulture = CultureInfo.GetCultureInfo("tr-TR");
    private readonly IPrayerTimesService prayerTimesService;
    private readonly IPrayerTrackingService? prayerTrackingService;
    private readonly ICalendarGridCalculator gridCalculator;
    private readonly Func<DateTime> clock;
    private readonly DispatcherTimer? countdownTimer;
    private PrayerTimesSnapshot? lastSnapshot;
    private PrayerTrackingOverview? lastTrackingOverview;
    private IReadOnlyList<PrayerDayLogSnapshot> loadedMonthLogs = [];
    private bool suppressSave;
    private bool disposed;

    public PrayerTimesViewModel(
        IPrayerTimesService prayerTimesService,
        bool enableTimer = true,
        IPrayerTrackingService? prayerTrackingService = null,
        Func<DateTime>? clock = null,
        ICalendarGridCalculator? gridCalculator = null)
    {
        this.prayerTimesService = prayerTimesService ?? throw new ArgumentNullException(nameof(prayerTimesService));
        this.prayerTrackingService = prayerTrackingService;
        this.gridCalculator = gridCalculator ?? new Services.CalendarGridCalculator();
        this.clock = clock ?? (() => DateTime.Now);
        DateOnly initialToday = DateOnly.FromDateTime(this.clock());
        selectedDate = initialToday;
        calendarDisplayYear = initialToday.Year;
        calendarDisplayMonth = initialToday.Month;
        miniCalendarYear = initialToday.Year;
        miniCalendarMonth = initialToday.Month;

        Cities = prayerTimesService.GetCities();
        NotifyLeadOptions =
        [
            new(0, "Tam vaktinde"),
            new(5, "5 dk önce"),
            new(10, "10 dk önce"),
            new(15, "15 dk önce"),
            new(30, "30 dk önce")
        ];

        this.prayerTimesService.SettingsChanged += OnExternalSettingsChanged;
        if (this.prayerTrackingService is not null)
        {
            this.prayerTrackingService.TrackingChanged += OnExternalTrackingChanged;
        }

        if (enableTimer)
        {
            countdownTimer = new DispatcherTimer(DispatcherPriority.Normal)
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            countdownTimer.Tick += (_, _) => TickCountdown();
            countdownTimer.Start();
        }
    }

    public IReadOnlyList<PrayerCityInfo> Cities { get; }

    public IReadOnlyList<PrayerNotifyLeadOption> NotifyLeadOptions { get; }

    // --- Sekme Navigasyonu (Tab Navigation) ---
    [ObservableProperty]
    private PrayerPageTab activeTab = PrayerPageTab.Tracking;

    public bool IsTrackingTab => ActiveTab == PrayerPageTab.Tracking;

    public bool IsMonthlyCalendarTab => ActiveTab == PrayerPageTab.MonthlyCalendar;

    public bool IsAnalyticsTab => ActiveTab == PrayerPageTab.Analytics;

    public bool IsQazaTab => ActiveTab == PrayerPageTab.Qaza;

    public bool IsScheduleTab => ActiveTab == PrayerPageTab.Schedule;

    partial void OnActiveTabChanged(PrayerPageTab value)
    {
        OnPropertyChanged(nameof(IsTrackingTab));
        OnPropertyChanged(nameof(IsMonthlyCalendarTab));
        OnPropertyChanged(nameof(IsAnalyticsTab));
        OnPropertyChanged(nameof(IsQazaTab));
        OnPropertyChanged(nameof(IsScheduleTab));
    }

    // --- Canlı Ezan Vakti Özellikleri (Live Prayer Times Properties) ---
    [ObservableProperty]
    private string selectedCityKey = "istanbul";

    [ObservableProperty]
    private string cityDisplayName = "İstanbul";

    [ObservableProperty]
    private string gregorianDateText = string.Empty;

    [ObservableProperty]
    private string hijriDateText = string.Empty;

    [ObservableProperty]
    private string currentPrayerName = string.Empty;

    [ObservableProperty]
    private string nextPrayerName = string.Empty;

    [ObservableProperty]
    private string nextPrayerTimeText = string.Empty;

    [ObservableProperty]
    private string digitalCountdownText = "00:00:00";

    [ObservableProperty]
    private string compactRemainingText = string.Empty;

    [ObservableProperty]
    private double progressPercent;

    [ObservableProperty]
    private string heroBadgeText = "SIRADAKİ VAKİT";

    [ObservableProperty]
    private IReadOnlyList<PrayerCardItem> todayCards = [];

    [ObservableProperty]
    private IReadOnlyList<PrayerWeeklyRow> weeklyRows = [];

    [ObservableProperty]
    private bool showInTaskbar = true;

    [ObservableProperty]
    private bool enableNotifications = true;

    [ObservableProperty]
    private int notifyMinutesBefore = 10;

    [ObservableProperty]
    private int fajrOffsetMinutes;

    [ObservableProperty]
    private int sunriseOffsetMinutes;

    [ObservableProperty]
    private int dhuhrOffsetMinutes;

    [ObservableProperty]
    private int asrOffsetMinutes;

    [ObservableProperty]
    private int maghribOffsetMinutes;

    [ObservableProperty]
    private int ishaOffsetMinutes;

    // --- Günlük 5 Vakit Namaz Takibi Özellikleri (Daily 5-Prayer Tracking Properties) ---
    [ObservableProperty]
    private DateOnly selectedDate;

    [ObservableProperty]
    private string selectedDateDisplayText = string.Empty;

    [ObservableProperty]
    private bool isSelectedDateToday = true;

    [ObservableProperty]
    private bool canGoNextDay;

    [ObservableProperty]
    private IReadOnlyList<PrayerSlotTrackingCard> trackingSlots = [];

    // Outlook To Do tarzı bölünmüş vakit listesi: Kılınacaklar (üstte) ve açılır "Kılındı N" (altta).
    // Outlook To Do style split prayer lists: pending slots on top and collapsible "Completed N" below.
    [ObservableProperty]
    private IReadOnlyList<PrayerSlotTrackingCard> pendingTrackingSlots = [];

    [ObservableProperty]
    private IReadOnlyList<PrayerSlotTrackingCard> completedTrackingSlots = [];

    [ObservableProperty]
    private bool hasPendingPrayers = true;

    [ObservableProperty]
    private bool hasCompletedPrayers;

    [ObservableProperty]
    private bool isCompletedPrayersExpanded = true;

    // Outlook tarzı Sol Mini Takvim + 12 Aylık Yıl Seçici ve Aylık Namaz Izgarası.
    // Outlook-style Left Mini Calendar + 12-Month Year Picker and Monthly Prayer Grid.
    [ObservableProperty]
    private int calendarDisplayYear;

    [ObservableProperty]
    private int calendarDisplayMonth;

    [ObservableProperty]
    private string monthDisplayTitle = string.Empty;

    [ObservableProperty]
    private int miniCalendarYear;

    [ObservableProperty]
    private int miniCalendarMonth;

    [ObservableProperty]
    private bool isMiniMonthPickerOpen;

    [ObservableProperty]
    private string miniCalendarHeaderText = string.Empty;

    [ObservableProperty]
    private IReadOnlyList<MiniCalendarDayCell> miniCalendarDays = [];

    [ObservableProperty]
    private IReadOnlyList<MiniCalendarMonthOption> miniCalendarMonths = [];

    [ObservableProperty]
    private IReadOnlyList<PrayerMonthGridDayCell> prayerMonthCells = [];

    [ObservableProperty]
    private IReadOnlyList<PrayerExtraRecord> extraPrayers = [];

    [ObservableProperty]
    private int selectedDayCompletedCount;

    [ObservableProperty]
    private double selectedDayCompletionPercent;

    [ObservableProperty]
    private string selectedDayProgressLabel = "0 / 5";

    [ObservableProperty]
    private string selectedDayEncouragementText = string.Empty;

    [ObservableProperty]
    private bool isSelectedDayComplete;

    [ObservableProperty]
    private int todayCompletedCount;

    [ObservableProperty]
    private double todayCompletionPercent;

    [ObservableProperty]
    private string todayProgressLabel = "0 / 5";

    // --- Analitik ve Isı Haritası Özellikleri (Analytics & Heatmap Properties) ---
    [ObservableProperty]
    private int currentStreakDays;

    [ObservableProperty]
    private int bestStreakDays;

    [ObservableProperty]
    private string activeWindowLabel = "Son 30 gün";

    [ObservableProperty]
    private double windowCompletionPercent;

    [ObservableProperty]
    private string windowCompletionLabel = "%0";

    [ObservableProperty]
    private string windowRatioLabel = "0 / 0 vakit";

    [ObservableProperty]
    private int congregationCountInWindow;

    [ObservableProperty]
    private string congregationRateLabel = "%0";

    [ObservableProperty]
    private int sunnahCountInWindow;

    [ObservableProperty]
    private string analyticsInsightMessage = string.Empty;

    [ObservableProperty]
    private IReadOnlyList<PrayerSlotAnalytics> slotAnalytics = [];

    [ObservableProperty]
    private IReadOnlyList<PrayerMatrixDayHeader> matrixDayHeaders = [];

    [ObservableProperty]
    private IReadOnlyList<PrayerMatrixRow> matrixRows = [];

    [ObservableProperty]
    private IReadOnlyList<PrayerHeatmapCell> heatmapCells = [];

    // --- Kaza Defteri Özellikleri (Qaza Ledger Properties) ---
    [ObservableProperty]
    private IReadOnlyList<PrayerQazaCardItem> qazaItems = [];

    [ObservableProperty]
    private int totalQazaRemaining;

    [ObservableProperty]
    private int totalQazaCompleted;

    [ObservableProperty]
    private string qazaEstimatedCompletionText = "Kaza borcu kaydı bulunmuyor.";

    [ObservableProperty]
    private string bulkQazaYearsText = "0";

    [ObservableProperty]
    private string bulkQazaMonthsText = "0";

    [ObservableProperty]
    private string bulkQazaDaysText = "0";

    [ObservableProperty]
    private string bulkQazaPreviewText = "Eklemek istediğiniz yıl, ay veya gün sayısını girin.";

    // --- Bildirim Çubuğu (Feedback InfoBar) ---
    [ObservableProperty]
    private string statusMessage = string.Empty;

    [ObservableProperty]
    private bool hasStatusMessage;

    partial void OnBulkQazaYearsTextChanged(string value) => UpdateBulkQazaPreview();

    partial void OnBulkQazaMonthsTextChanged(string value) => UpdateBulkQazaPreview();

    partial void OnBulkQazaDaysTextChanged(string value) => UpdateBulkQazaPreview();

    // Hem canlı ezan vakitlerini hem de SQLite namaz takip + kaza verilerini yükler.
    // Loads both live astronomical prayer times and persisted SQLite tracking/Qaza data.
    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        Refresh();
        await RefreshTrackingAsync(cancellationToken);
    }

    // Tüm ezan vakitlerini ve kullanıcı tercihlerini yeniden yükler.
    // Reloads all prayer times and persisted preferences from the service.
    public void Refresh(DateTime? nowOverride = null)
    {
        DateTime now = nowOverride ?? clock();
        PrayerTimesSnapshot snapshot = prayerTimesService.GetSnapshot(now);
        ApplySnapshot(snapshot, syncSettingsToControls: true);

        if (lastTrackingOverview is not null)
        {
            ApplyTrackingOverview(lastTrackingOverview);
        }
    }

    // SQLite üzerinden seçili gün, istatistikler ve kaza defterini yeniler.
    // Refreshes selected day tracking state, analytics, and Qaza ledger from SQLite.
    public async Task RefreshTrackingAsync(CancellationToken cancellationToken = default)
    {
        if (prayerTrackingService is null)
        {
            return;
        }

        DateOnly today = DateOnly.FromDateTime(clock());
        if (SelectedDate > today)
        {
            SelectedDate = today;
        }

        PrayerTrackingOverview overview = await prayerTrackingService.GetOverviewAsync(
            SelectedDate,
            today,
            cancellationToken);

        // Aylık ızgara ve sol mini takvimdeki tüm günleri kapsayacak şekilde kayıtları çek.
        // Fetch logs spanning both the monthly grid and the left mini calendar range.
        CalendarMonthGridBounds mainBounds = gridCalculator.GetMonthGridBounds(CalendarDisplayYear, CalendarDisplayMonth);
        CalendarMonthGridBounds miniBounds = gridCalculator.GetMonthGridBounds(MiniCalendarYear, MiniCalendarMonth);
        DateOnly fetchFrom = mainBounds.GridStart < miniBounds.GridStart ? mainBounds.GridStart : miniBounds.GridStart;
        DateOnly fetchThrough = mainBounds.GridEnd > miniBounds.GridEnd ? mainBounds.GridEnd : miniBounds.GridEnd;

        loadedMonthLogs = await prayerTrackingService.GetLogsInRangeAsync(
            fetchFrom,
            fetchThrough,
            cancellationToken);

        ApplyTrackingOverview(overview);
    }

    // Üst sekme değiştirme komutu. // Switches the active segmented view tab.
    [RelayCommand]
    private void SelectTab(PrayerPageTab tab) => ActiveTab = tab;

    // Açılır "Kılındı (N)" bölümünü açıp kapatır. // Expands or collapses the Completed prayers group.
    [RelayCommand]
    private void ToggleCompletedPrayers() => IsCompletedPrayersExpanded = !IsCompletedPrayersExpanded;

    // Sol mini takvimde "Aralık 2026" <-> "2027 (Oca..Ara)" 12 ay seçici arasında geçiş yapar.
    // Flips mini calendar between day view and 12-month year picker.
    [RelayCommand]
    private void ToggleMiniMonthPicker()
    {
        IsMiniMonthPickerOpen = !IsMiniMonthPickerOpen;
        RebuildCalendarGrids(DateOnly.FromDateTime(clock()));
    }

    [RelayCommand]
    private async Task MiniPreviousAsync()
    {
        if (IsMiniMonthPickerOpen)
        {
            MiniCalendarYear = Math.Max(2000, MiniCalendarYear - 1);
            RebuildCalendarGrids(DateOnly.FromDateTime(clock()));
            return;
        }

        DateOnly prev = new DateOnly(MiniCalendarYear, MiniCalendarMonth, 1).AddMonths(-1);
        MiniCalendarYear = prev.Year;
        MiniCalendarMonth = prev.Month;
        await RefreshTrackingAsync();
    }

    [RelayCommand]
    private async Task MiniNextAsync()
    {
        if (IsMiniMonthPickerOpen)
        {
            MiniCalendarYear = Math.Min(2100, MiniCalendarYear + 1);
            RebuildCalendarGrids(DateOnly.FromDateTime(clock()));
            return;
        }

        DateOnly next = new DateOnly(MiniCalendarYear, MiniCalendarMonth, 1).AddMonths(1);
        MiniCalendarYear = next.Year;
        MiniCalendarMonth = next.Month;
        await RefreshTrackingAsync();
    }

    [RelayCommand]
    private async Task SelectMiniMonthAsync(MiniCalendarMonthOption? option)
    {
        if (option is null)
        {
            return;
        }

        CalendarDisplayYear = option.Year;
        CalendarDisplayMonth = option.Month;
        MiniCalendarYear = option.Year;
        MiniCalendarMonth = option.Month;
        IsMiniMonthPickerOpen = false;
        await RefreshTrackingAsync();
    }

    [RelayCommand]
    private async Task PreviousMonthAsync()
    {
        DateOnly prev = new DateOnly(CalendarDisplayYear, CalendarDisplayMonth, 1).AddMonths(-1);
        CalendarDisplayYear = prev.Year;
        CalendarDisplayMonth = prev.Month;
        MiniCalendarYear = prev.Year;
        MiniCalendarMonth = prev.Month;
        await RefreshTrackingAsync();
    }

    [RelayCommand]
    private async Task NextMonthAsync()
    {
        DateOnly next = new DateOnly(CalendarDisplayYear, CalendarDisplayMonth, 1).AddMonths(1);
        CalendarDisplayYear = next.Year;
        CalendarDisplayMonth = next.Month;
        MiniCalendarYear = next.Year;
        MiniCalendarMonth = next.Month;
        await RefreshTrackingAsync();
    }

    // Bir önceki güne geçer. // Moves selected tracking date one day back.
    [RelayCommand]
    private async Task PreviousDayAsync()
    {
        SelectedDate = SelectedDate.AddDays(-1);
        CalendarDisplayYear = SelectedDate.Year;
        CalendarDisplayMonth = SelectedDate.Month;
        MiniCalendarYear = SelectedDate.Year;
        MiniCalendarMonth = SelectedDate.Month;
        await RefreshTrackingAsync();
    }

    // Bir sonraki güne geçer (bugünden ileri gitmez). // Moves one day forward, clamped at today.
    [RelayCommand]
    private async Task NextDayAsync()
    {
        DateOnly today = DateOnly.FromDateTime(clock());
        if (SelectedDate >= today)
        {
            return;
        }

        SelectedDate = SelectedDate.AddDays(1);
        CalendarDisplayYear = SelectedDate.Year;
        CalendarDisplayMonth = SelectedDate.Month;
        MiniCalendarYear = SelectedDate.Year;
        MiniCalendarMonth = SelectedDate.Month;
        await RefreshTrackingAsync();
    }

    // Hızla bugüne döner. // Jumps selected date and calendars back to today.
    [RelayCommand]
    private async Task GoToTodayAsync()
    {
        DateOnly today = DateOnly.FromDateTime(clock());
        SelectedDate = today;
        CalendarDisplayYear = today.Year;
        CalendarDisplayMonth = today.Month;
        MiniCalendarYear = today.Year;
        MiniCalendarMonth = today.Month;
        IsMiniMonthPickerOpen = false;
        await RefreshTrackingAsync();
    }

    // Mini takvim, aylık ızgara veya ısı haritasından belirli bir günü seçer.
    // Selects a specific date from mini calendar, monthly grid, or heatmap.
    [RelayCommand]
    private async Task SelectDateAsync(DateOnly date)
    {
        DateOnly today = DateOnly.FromDateTime(clock());
        if (date > today)
        {
            ShowFeedback("Gelecek günler için namaz işareti eklenemez; geçmiş veya bugünü seçebilirsin.");
            return;
        }

        SelectedDate = date;
        CalendarDisplayYear = date.Year;
        CalendarDisplayMonth = date.Month;
        MiniCalendarYear = date.Year;
        MiniCalendarMonth = date.Month;
        ActiveTab = PrayerPageTab.Tracking;
        await RefreshTrackingAsync();
    }

    // Tek tıkla bir namaz vaktini Vaktinde Kılındı <-> Kılınmadı arasında değiştirir.
    // One-click primary toggle switching a prayer between OnTime and NotPrayed.
    [RelayCommand]
    private async Task TogglePrayerSlotAsync(DailyPrayerSlot slot)
    {
        if (prayerTrackingService is null)
        {
            return;
        }

        await prayerTrackingService.TogglePrayerAsync(SelectedDate, slot, DateOnly.FromDateTime(clock()));
        await RefreshTrackingAsync();
    }

    // Hızlı durum çipiyle Vaktinde / Cemaatle / Kaza / Mazeretli durumunu atar (aynıysa kaldırır).
    // Assigns a specific completion status via inline chip (toggles off if already selected).
    [RelayCommand]
    private async Task SetPrayerSlotStatusAsync(string? parameter)
    {
        if (prayerTrackingService is null || string.IsNullOrWhiteSpace(parameter))
        {
            return;
        }

        string[] parts = parameter.Split(':');
        if (parts.Length != 2 ||
            !Enum.TryParse(parts[0], ignoreCase: true, out DailyPrayerSlot slot) ||
            !Enum.TryParse(parts[1], ignoreCase: true, out PrayerCompletionStatus targetStatus))
        {
            return;
        }

        PrayerCompletionStatus currentStatus = lastTrackingOverview?.SelectedDay.Slots
            .FirstOrDefault(s => s.Slot == slot)?.Status ?? PrayerCompletionStatus.NotPrayed;

        PrayerCompletionStatus resolved = currentStatus == targetStatus
            ? PrayerCompletionStatus.NotPrayed
            : targetStatus;

        await prayerTrackingService.SetPrayerStatusAsync(
            SelectedDate,
            slot,
            resolved,
            todayOverride: DateOnly.FromDateTime(clock()));
        await RefreshTrackingAsync();
    }

    // İlgili vaktin sünnetini tek tıkla açıp kapatır. // Toggles Sunnah completion for a daily prayer slot.
    [RelayCommand]
    private async Task ToggleSunnahAsync(DailyPrayerSlot slot)
    {
        if (prayerTrackingService is null)
        {
            return;
        }

        await prayerTrackingService.ToggleSunnahAsync(SelectedDate, slot, DateOnly.FromDateTime(clock()));
        await RefreshTrackingAsync();
    }

    // Vitir, Kuşluk, Teheccüd veya Evvabin ek ibadetini tek tıkla açıp kapatır.
    // Toggles optional daily extra prayers (Witr, Duha, Tahajjud, Awwabin).
    [RelayCommand]
    private async Task ToggleExtraPrayerAsync(ExtraPrayerKind kind)
    {
        if (prayerTrackingService is null)
        {
            return;
        }

        await prayerTrackingService.ToggleExtraPrayerAsync(SelectedDate, kind, DateOnly.FromDateTime(clock()));
        await RefreshTrackingAsync();
    }

    // 7 günlük matris hücresine tıklandığında o günün ilgili vaktini doğrudan değiştirir.
    // Clicking a cell in the 7-day matrix toggles that prayer slot directly on that date.
    [RelayCommand]
    private async Task ToggleMatrixCellAsync(PrayerMatrixCell? cell)
    {
        if (prayerTrackingService is null || cell is null)
        {
            return;
        }

        await prayerTrackingService.TogglePrayerAsync(cell.Date, cell.Slot, DateOnly.FromDateTime(clock()));
        await RefreshTrackingAsync();
    }

    // Seçili günün kalan vakitlerini tek tıkla Vaktinde olarak işaretler.
    // Marks all remaining unlogged prayers for the selected day as OnTime.
    [RelayCommand]
    private async Task MarkAllOnTimeAsync()
    {
        if (prayerTrackingService is null)
        {
            return;
        }

        await prayerTrackingService.MarkAllPrayersAsync(
            SelectedDate,
            PrayerCompletionStatus.OnTime,
            DateOnly.FromDateTime(clock()));
        await RefreshTrackingAsync();
        ShowFeedback("Seçili günün 5 vakti tamamlandı olarak işaretlendi.");
    }

    // Seçili günü seriyi bozmadan Mazeretli olarak işaretler.
    // Marks the selected date as Excused without breaking the streak.
    [RelayCommand]
    private async Task MarkDayExcusedAsync()
    {
        if (prayerTrackingService is null)
        {
            return;
        }

        await prayerTrackingService.MarkAllPrayersAsync(
            SelectedDate,
            PrayerCompletionStatus.Excused,
            DateOnly.FromDateTime(clock()));
        await RefreshTrackingAsync();
        ShowFeedback("Seçili gün mazeretli olarak kaydedildi (serin korunur).");
    }

    // Seçili günün tüm işaretlerini temizler. // Clears all logs for the selected date.
    [RelayCommand]
    private async Task ClearSelectedDayAsync()
    {
        if (prayerTrackingService is null)
        {
            return;
        }

        await prayerTrackingService.ClearDayAsync(SelectedDate);
        await RefreshTrackingAsync();
        ShowFeedback("Seçili günün namaz kayıtları temizlendi.");
    }

    // Kaza defterinde seçili vakitten 1 kaza kılındı olarak düşer.
    // Marks 1 Qaza prayer completed for the selected slot.
    [RelayCommand]
    private async Task CompleteQazaAsync(QazaPrayerSlot slot)
    {
        if (prayerTrackingService is null)
        {
            return;
        }

        await prayerTrackingService.CompleteQazaAsync(slot, 1);
        await RefreshTrackingAsync();
        ShowFeedback($"{PrayerTrackingMetadata.GetQazaDisplayName(slot)} kaza namazı kılındı olarak işlendi.");
    }

    // Kaza borcuna +1 ekler. // Increments remaining Qaza balance by 1.
    [RelayCommand]
    private async Task IncrementQazaAsync(QazaPrayerSlot slot)
    {
        if (prayerTrackingService is null)
        {
            return;
        }

        await prayerTrackingService.AdjustQazaRemainingAsync(slot, 1);
        await RefreshTrackingAsync();
    }

    // Kaza borcunu -1 düzeltir (tamamlanan sayacını artırmadan).
    // Decrements remaining Qaza balance by 1 as a manual correction.
    [RelayCommand]
    private async Task DecrementQazaAsync(QazaPrayerSlot slot)
    {
        if (prayerTrackingService is null)
        {
            return;
        }

        await prayerTrackingService.AdjustQazaRemainingAsync(slot, -1);
        await RefreshTrackingAsync();
    }

    // Kaza Hesaplayıcı: girilen yıl/ay/gün toplamını 6 vakte (Sabah..Vitir) ekler.
    // Qaza Calculator: adds computed total days across all 6 Qaza prayer slots.
    [RelayCommand]
    private async Task AddBulkQazaAsync()
    {
        if (prayerTrackingService is null)
        {
            return;
        }

        int totalDays = ComputeBulkQazaDays();
        if (totalDays <= 0)
        {
            ShowFeedback("Toplu ekleme için en az 1 gün, ay veya yıl girmelisiniz.");
            return;
        }

        await prayerTrackingService.AddBulkQazaDaysAsync(totalDays);
        BulkQazaYearsText = "0";
        BulkQazaMonthsText = "0";
        BulkQazaDaysText = "0";
        await RefreshTrackingAsync();
        ShowFeedback($"{totalDays} günlük ({totalDays * 6} vakit) kaza kaydı deftere eklendi.");
    }

    partial void OnSelectedCityKeyChanged(string value)
    {
        if (suppressSave || string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        SaveCurrentSettings($"Şehir \"{prayerTimesService.ResolveCity(value).Name}\" olarak güncellendi.");
    }

    partial void OnShowInTaskbarChanged(bool value)
    {
        if (suppressSave) return;
        SaveCurrentSettings(value
            ? "Ezan vakti sol alt görev çubuğunda etkinleştirildi."
            : "Ezan vakti görev çubuğundan gizlendi.");
    }

    partial void OnEnableNotificationsChanged(bool value)
    {
        if (suppressSave) return;
        SaveCurrentSettings(value
            ? "Ezan vakti hatırlatma bildirimleri açıldı."
            : "Ezan vakti bildirimleri kapatıldı.");
    }

    partial void OnNotifyMinutesBeforeChanged(int value)
    {
        if (suppressSave) return;
        SaveCurrentSettings();
    }

    // Temkin dakika sapmalarını -1 / +1 adımla ayarlama komutu.
    // Command to increment or decrement an individual prayer's minute offset.
    [RelayCommand]
    private void AdjustOffset(string? parameter)
    {
        if (string.IsNullOrWhiteSpace(parameter))
        {
            return;
        }

        string[] parts = parameter.Split(':');
        if (parts.Length != 2 || !int.TryParse(parts[1], out int delta))
        {
            return;
        }

        switch (parts[0])
        {
            case "Fajr": FajrOffsetMinutes = Math.Clamp(FajrOffsetMinutes + delta, -30, 30); break;
            case "Sunrise": SunriseOffsetMinutes = Math.Clamp(SunriseOffsetMinutes + delta, -30, 30); break;
            case "Dhuhr": DhuhrOffsetMinutes = Math.Clamp(DhuhrOffsetMinutes + delta, -30, 30); break;
            case "Asr": AsrOffsetMinutes = Math.Clamp(AsrOffsetMinutes + delta, -30, 30); break;
            case "Maghrib": MaghribOffsetMinutes = Math.Clamp(MaghribOffsetMinutes + delta, -30, 30); break;
            case "Isha": IshaOffsetMinutes = Math.Clamp(IshaOffsetMinutes + delta, -30, 30); break;
            default: return;
        }

        SaveCurrentSettings();
    }

    // Tüm temkin dakika sapmalarını sıfırlar. // Resets all per-prayer calibration offsets back to zero.
    [RelayCommand]
    private void ResetOffsets()
    {
        suppressSave = true;
        try
        {
            FajrOffsetMinutes = 0;
            SunriseOffsetMinutes = 0;
            DhuhrOffsetMinutes = 0;
            AsrOffsetMinutes = 0;
            MaghribOffsetMinutes = 0;
            IshaOffsetMinutes = 0;
        }
        finally
        {
            suppressSave = false;
        }

        SaveCurrentSettings("Tüm dakika kalibrasyonları Diyanet varsayılanına sıfırlandı.");
    }

    private void SaveCurrentSettings(string? feedback = null)
    {
        PrayerSettings updated = new(
            SelectedCityKey,
            ShowInTaskbar,
            EnableNotifications,
            Math.Clamp(NotifyMinutesBefore, 0, 60),
            Math.Clamp(FajrOffsetMinutes, -30, 30),
            Math.Clamp(SunriseOffsetMinutes, -30, 30),
            Math.Clamp(DhuhrOffsetMinutes, -30, 30),
            Math.Clamp(AsrOffsetMinutes, -30, 30),
            Math.Clamp(MaghribOffsetMinutes, -30, 30),
            Math.Clamp(IshaOffsetMinutes, -30, 30));

        _ = prayerTimesService.SaveSettingsAsync(updated);
        ApplySnapshot(prayerTimesService.GetSnapshot(clock()), syncSettingsToControls: false);
        if (lastTrackingOverview is not null)
        {
            ApplyTrackingOverview(lastTrackingOverview);
        }

        if (!string.IsNullOrWhiteSpace(feedback))
        {
            ShowFeedback(feedback);
        }
    }

    private void ShowFeedback(string message)
    {
        StatusMessage = message;
        HasStatusMessage = true;
    }

    private void TickCountdown()
    {
        if (disposed)
        {
            return;
        }

        DateTime now = clock();
        bool dayRolledOver = lastSnapshot is not null &&
            DateOnly.FromDateTime(now) != DateOnly.FromDateTime(lastSnapshot.Now);

        if (lastSnapshot is null || now >= lastSnapshot.NextPrayer.Time || dayRolledOver)
        {
            ApplySnapshot(prayerTimesService.GetSnapshot(now), syncSettingsToControls: false);
            if (dayRolledOver)
            {
                SelectedDate = DateOnly.FromDateTime(now);
                _ = RefreshTrackingAsync();
            }
            else if (lastTrackingOverview is not null)
            {
                ApplyTrackingOverview(lastTrackingOverview);
            }

            return;
        }

        TimeSpan remaining = lastSnapshot.NextPrayer.Time - now;
        if (remaining < TimeSpan.Zero)
        {
            remaining = TimeSpan.Zero;
        }

        DateTime previousTime = lastSnapshot.CurrentPrayer?.Time ?? now;
        double totalWindowSeconds = (lastSnapshot.NextPrayer.Time - previousTime).TotalSeconds;
        double elapsedSeconds = (now - previousTime).TotalSeconds;
        double progress = totalWindowSeconds > 0
            ? Math.Clamp(Math.Round((elapsedSeconds / totalWindowSeconds) * 100.0, 1), 0.0, 100.0)
            : 0.0;

        PrayerTimesSnapshot ticked = lastSnapshot with
        {
            Now = now,
            TimeRemaining = remaining,
            ProgressPercent = progress
        };

        string previousCompact = CompactRemainingText;
        lastSnapshot = ticked;
        DigitalCountdownText = ticked.DigitalCountdownText;
        CompactRemainingText = ticked.CompactRemainingText;
        ProgressPercent = ticked.ProgressPercent;

        // Dakika değiştiğinde sıradaki vakit kartının alt bilgisini de canlı güncelle.
        // Sync the next-prayer card subtitle whenever the minute-level remaining label changes.
        if (!string.Equals(previousCompact, CompactRemainingText, StringComparison.Ordinal))
        {
            TodayCards = ticked.TodayEntries
                .Select(entry => BuildPrayerCard(entry, CompactRemainingText))
                .ToArray();
        }
    }

    private void ApplySnapshot(PrayerTimesSnapshot snapshot, bool syncSettingsToControls)
    {
        lastSnapshot = snapshot;

        if (syncSettingsToControls)
        {
            suppressSave = true;
            try
            {
                SelectedCityKey = snapshot.City.Key;
                ShowInTaskbar = snapshot.Settings.ShowInTaskbar;
                EnableNotifications = snapshot.Settings.EnableNotifications;
                NotifyMinutesBefore = snapshot.Settings.NotifyMinutesBefore;
                FajrOffsetMinutes = snapshot.Settings.FajrOffsetMinutes;
                SunriseOffsetMinutes = snapshot.Settings.SunriseOffsetMinutes;
                DhuhrOffsetMinutes = snapshot.Settings.DhuhrOffsetMinutes;
                AsrOffsetMinutes = snapshot.Settings.AsrOffsetMinutes;
                MaghribOffsetMinutes = snapshot.Settings.MaghribOffsetMinutes;
                IshaOffsetMinutes = snapshot.Settings.IshaOffsetMinutes;
            }
            finally
            {
                suppressSave = false;
            }
        }

        CityDisplayName = snapshot.City.Name;
        HeroBadgeText = $"SIRADAKİ VAKİT • {snapshot.City.Name.ToUpper(TurkishCulture)}";
        GregorianDateText = snapshot.Now.ToString("d MMMM yyyy, dddd", TurkishCulture);
        HijriDateText = snapshot.HijriDateText;
        CurrentPrayerName = snapshot.CurrentPrayer?.DisplayName ?? "İmsak";
        NextPrayerName = snapshot.NextPrayer.DisplayName;
        NextPrayerTimeText = snapshot.NextPrayer.FormattedTime;
        DigitalCountdownText = snapshot.DigitalCountdownText;
        CompactRemainingText = snapshot.CompactRemainingText;
        ProgressPercent = snapshot.ProgressPercent;

        TodayCards = snapshot.TodayEntries
            .Select(entry => BuildPrayerCard(entry, snapshot.CompactRemainingText))
            .ToArray();

        DateOnly today = DateOnly.FromDateTime(snapshot.Now);
        WeeklyRows = snapshot.WeeklySchedule
            .Select(day => new PrayerWeeklyRow(
                day.Date == today
                    ? $"Bugün ({day.Date.ToDateTime(TimeOnly.MinValue).ToString("d MMM", TurkishCulture)})"
                    : day.Date.ToDateTime(TimeOnly.MinValue).ToString("d MMM ddd", TurkishCulture),
                day.Date == today,
                FindTime(day, PrayerName.Fajr),
                FindTime(day, PrayerName.Sunrise),
                FindTime(day, PrayerName.Dhuhr),
                FindTime(day, PrayerName.Asr),
                FindTime(day, PrayerName.Maghrib),
                FindTime(day, PrayerName.Isha)))
            .ToArray();
    }

    private void ApplyTrackingOverview(PrayerTrackingOverview overview)
    {
        lastTrackingOverview = overview;
        DateOnly today = overview.Today;
        DateOnly selected = overview.SelectedDate;

        SelectedDate = selected;
        IsSelectedDateToday = selected == today;
        CanGoNextDay = selected < today;
        SelectedDateDisplayText = FormatSelectedDateHeading(selected, today);

        // Seçili gün için Diyanet vakit saatlerini çek (geçmiş günler dahil gerçek vakit aralığı).
        // Compute exact Diyanet prayer times for the selected date (including historical days).
        PrayerTimesSnapshot dayTimesSnapshot = selected == today && lastSnapshot is not null
            ? lastSnapshot
            : prayerTimesService.GetSnapshot(selected.ToDateTime(new TimeOnly(12, 0)));

        bool isFriday = selected.DayOfWeek == DayOfWeek.Friday;

        TrackingSlots = overview.SelectedDay.Slots
            .Select(slotRecord => BuildTrackingCard(slotRecord, dayTimesSnapshot, isSelectedToday: selected == today, isFriday))
            .ToArray();

        // Outlook To Do bölünmesi: henüz kılınmayanlar üstte, kılınanlar açılır "Kılındı" grubunda.
        // Outlook To Do split: unprayed slots on top, completed slots inside collapsible "Kılındı" group.
        PendingTrackingSlots = TrackingSlots.Where(s => !s.IsCompleted).ToArray();
        CompletedTrackingSlots = TrackingSlots.Where(s => s.IsCompleted).ToArray();
        HasPendingPrayers = PendingTrackingSlots.Count > 0;
        HasCompletedPrayers = CompletedTrackingSlots.Count > 0;

        RebuildCalendarGrids(today);

        ExtraPrayers = overview.SelectedDay.Extras;
        SelectedDayCompletedCount = overview.SelectedDay.CompletedCount;
        SelectedDayCompletionPercent = overview.SelectedDay.CompletionPercent;
        SelectedDayProgressLabel = $"{overview.SelectedDay.CompletedCount} / 5";
        IsSelectedDayComplete = overview.SelectedDay.IsPerfectDay;
        SelectedDayEncouragementText = PrayerTrackingMetadata.BuildDailyEncouragement(
            overview.SelectedDay.CompletedCount,
            overview.SelectedDay.CongregationCount,
            selected == today);

        TodayCompletedCount = overview.TodaySummary.CompletedCount;
        TodayCompletionPercent = overview.TodaySummary.CompletionPercent;
        TodayProgressLabel = $"{overview.TodaySummary.CompletedCount} / 5";

        // Analitik metrikleri bağla. // Bind analytics metrics.
        PrayerAnalyticsSummary a = overview.Analytics;
        CurrentStreakDays = a.CurrentStreakDays;
        BestStreakDays = a.BestStreakDays;
        ActiveWindowLabel = a.ActiveWindowDays > 0 ? $"Son {a.ActiveWindowDays} gün" : "Son 30 gün";
        WindowCompletionPercent = a.WindowCompletionPercent;
        WindowCompletionLabel = $"%{(int)Math.Round(a.WindowCompletionPercent)}";
        WindowRatioLabel = $"{a.TotalPerformedInWindow} / {a.TotalEligibleInWindow} vakit";
        CongregationCountInWindow = a.CongregationCountInWindow;
        CongregationRateLabel = $"%{(int)Math.Round(a.CongregationRatePercent)}";
        SunnahCountInWindow = a.SunnahCountInWindow;
        AnalyticsInsightMessage = a.InsightMessage;
        SlotAnalytics = a.SlotStats;
        MatrixDayHeaders = a.LastSevenDayHeaders;
        MatrixRows = a.LastSevenDayMatrix;
        HeatmapCells = a.Last28DayHeatmap;

        // Kaza defteri metrikleri bağla. // Bind Qaza ledger metrics.
        PrayerQazaLedgerSummary q = overview.QazaLedger;
        QazaItems = q.Slots
            .Select(s => new PrayerQazaCardItem(s.Slot, s.DisplayName, s.RemainingCount, s.CompletedCount))
            .ToArray();
        TotalQazaRemaining = q.TotalRemaining;
        TotalQazaCompleted = q.TotalCompleted;
        QazaEstimatedCompletionText = q.TotalRemaining == 0
            ? "Kaza borcu kaydı bulunmuyor."
            : FormatEstimatedDuration(q.EstimatedDaysAtOneDayPerDay);
    }

    private static PrayerSlotTrackingCard BuildTrackingCard(
        PrayerSlotRecord slotRecord,
        PrayerTimesSnapshot timesSnapshot,
        bool isSelectedToday,
        bool isFriday)
    {
        PrayerName prayerName = PrayerTrackingMetadata.ToPrayerName(slotRecord.Slot);
        PrayerTimeEntry? entry = timesSnapshot.TodayEntries.FirstOrDefault(e => e.Name == prayerName);
        PrayerTimeEntry? sunriseEntry = timesSnapshot.TodayEntries.FirstOrDefault(e => e.Name == PrayerName.Sunrise);

        string timeWindow = slotRecord.Slot switch
        {
            DailyPrayerSlot.Sabah => entry is not null && sunriseEntry is not null
                ? $"İmsak {entry.FormattedTime} – Güneş {sunriseEntry.FormattedTime}"
                : entry?.FormattedTime ?? "--:--",
            _ => entry?.FormattedTime ?? "--:--"
        };

        bool isCurrent = isSelectedToday && (entry?.IsCurrent ?? false);
        bool isNext = isSelectedToday && (entry?.IsNext ?? false);
        bool isPassed = isSelectedToday && (entry?.IsPassed ?? false);

        string timeBadge = string.Empty;
        if (isCurrent)
        {
            timeBadge = "Şu An";
        }
        else if (isNext)
        {
            timeBadge = "Sıradaki";
        }
        else if (isPassed && !slotRecord.IsCompleted)
        {
            timeBadge = "Vakit Geçti";
        }

        SymbolRegular icon = slotRecord.Slot switch
        {
            DailyPrayerSlot.Sabah => SymbolRegular.WeatherMoon24,
            DailyPrayerSlot.Ogle => SymbolRegular.WeatherSunny24,
            DailyPrayerSlot.Ikindi => SymbolRegular.WeatherPartlyCloudyDay24,
            DailyPrayerSlot.Aksam => SymbolRegular.WeatherSunnyLow24,
            DailyPrayerSlot.Yatsi => SymbolRegular.WeatherMoon24,
            _ => SymbolRegular.Clock24
        };

        return new PrayerSlotTrackingCard(
            slotRecord.Slot,
            PrayerTrackingMetadata.GetDisplayName(slotRecord.Slot),
            IsFridayDhuhr: isFriday && slotRecord.Slot == DailyPrayerSlot.Ogle,
            PrayerTrackingMetadata.GetRekatSummary(slotRecord.Slot, isFriday),
            timeWindow,
            icon,
            slotRecord.Status,
            slotRecord.SunnahCompleted,
            isCurrent,
            isNext,
            timeBadge);
    }

    private int ComputeBulkQazaDays()
    {
        int years = ParseNonNegativeInt(BulkQazaYearsText);
        int months = ParseNonNegativeInt(BulkQazaMonthsText);
        int days = ParseNonNegativeInt(BulkQazaDaysText);
        return (years * 365) + (months * 30) + days;
    }

    private void UpdateBulkQazaPreview()
    {
        int totalDays = ComputeBulkQazaDays();
        BulkQazaPreviewText = totalDays <= 0
            ? "Eklemek istediğiniz yıl, ay veya gün sayısını girin."
            : $"Toplam {totalDays} gün • Her vakte +{totalDays} (toplam +{totalDays * 6} kaza) eklenecek.";
    }

    // Sol mini takvim, 12 aylık yıl seçici ve tam Outlook aylık namaz ızgarasını günceller.
    // Rebuilds left mini calendar, 12-month year picker, and full Outlook monthly prayer grid.
    private void RebuildCalendarGrids(DateOnly today)
    {
        MonthDisplayTitle = gridCalculator.FormatMonthYearTitle(CalendarDisplayYear, CalendarDisplayMonth);
        MiniCalendarHeaderText = IsMiniMonthPickerOpen
            ? MiniCalendarYear.ToString(CultureInfo.InvariantCulture)
            : gridCalculator.FormatMonthYearTitle(MiniCalendarYear, MiniCalendarMonth);

        Dictionary<DateOnly, Dictionary<DailyPrayerSlot, PrayerCompletionStatus>> statusByDate = [];
        foreach (PrayerDayLogSnapshot log in loadedMonthLogs)
        {
            if (!PrayerTrackingMetadata.IsCompletedStatus(log.Status))
            {
                continue;
            }

            if (!statusByDate.TryGetValue(log.Date, out var map))
            {
                map = [];
                statusByDate[log.Date] = map;
            }

            map[log.Slot] = log.Status;
        }

        HashSet<DateOnly> perfectDays = statusByDate
            .Where(kvp => kvp.Value.Count >= 5)
            .Select(kvp => kvp.Key)
            .ToHashSet();

        MiniCalendarDays = gridCalculator.BuildMiniCalendarDays(
            MiniCalendarYear,
            MiniCalendarMonth,
            today,
            SelectedDate,
            perfectDays);

        MiniCalendarMonths = gridCalculator.BuildMonthPickerOptions(
            MiniCalendarYear,
            CalendarDisplayYear,
            CalendarDisplayMonth,
            today);

        CalendarMonthGridBounds bounds = gridCalculator.GetMonthGridBounds(CalendarDisplayYear, CalendarDisplayMonth);
        int cellCount = bounds.TotalWeeks * 7;
        PrayerMonthGridDayCell[] cells = new PrayerMonthGridDayCell[cellCount];

        for (int i = 0; i < cellCount; i++)
        {
            DateOnly day = bounds.GridStart.AddDays(i);
            bool isFuture = day > today;
            statusByDate.TryGetValue(day, out var dayMap);

            PrayerMonthCellDot[] dots = PrayerTrackingMetadata.AllDailySlots
                .Select(slot =>
                {
                    PrayerCompletionStatus st = dayMap is not null && dayMap.TryGetValue(slot, out PrayerCompletionStatus found)
                        ? found
                        : PrayerCompletionStatus.NotPrayed;
                    string initial = slot switch
                    {
                        DailyPrayerSlot.Sabah => "S",
                        DailyPrayerSlot.Ogle => "Ö",
                        DailyPrayerSlot.Ikindi => "İ",
                        DailyPrayerSlot.Aksam => "A",
                        DailyPrayerSlot.Yatsi => "Y",
                        _ => "?"
                    };
                    string tip = $"{PrayerTrackingMetadata.GetDisplayName(slot)}: {PrayerTrackingMetadata.GetStatusLabel(st)}";
                    return new PrayerMonthCellDot(slot, initial, st, tip);
                })
                .ToArray();

            int completed = dayMap?.Count ?? 0;
            cells[i] = new PrayerMonthGridDayCell(
                day,
                gridCalculator.FormatGridCellDateLabel(day, CalendarDisplayMonth),
                IsCurrentMonth: day.Year == CalendarDisplayYear && day.Month == CalendarDisplayMonth,
                IsToday: day == today,
                IsSelected: day == SelectedDate,
                IsFuture: isFuture,
                CompletedCount: completed,
                Dots: dots);
        }

        PrayerMonthCells = cells;
    }

    private static int ParseNonNegativeInt(string? text) =>
        int.TryParse(text?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) && value > 0
            ? Math.Min(value, 50000)
            : 0;

    private static string FormatSelectedDateHeading(DateOnly selected, DateOnly today)
    {
        string formatted = selected.ToDateTime(TimeOnly.MinValue).ToString("d MMMM dddd", TurkishCulture);
        if (selected == today)
        {
            return $"Bugün • {formatted}";
        }

        if (selected == today.AddDays(-1))
        {
            return $"Dün • {formatted}";
        }

        return formatted;
    }

    private static string FormatEstimatedDuration(int days)
    {
        if (days <= 0)
        {
            return "Kaza borcu kaydı bulunmuyor.";
        }

        if (days < 30)
        {
            return $"Günde 1 gün kaza ile ~{days} günde tamamlanır.";
        }

        int years = days / 365;
        int remainingAfterYears = days % 365;
        int months = remainingAfterYears / 30;
        int remDays = remainingAfterYears % 30;

        if (years > 0)
        {
            return months > 0
                ? $"Günde 1 gün kaza ile ~{years} yıl {months} ayda tamamlanır."
                : $"Günde 1 gün kaza ile ~{years} yılda tamamlanır.";
        }

        return remDays > 0
            ? $"Günde 1 gün kaza ile ~{months} ay {remDays} günde tamamlanır."
            : $"Günde 1 gün kaza ile ~{months} ayda tamamlanır.";
    }

    private static PrayerCardItem BuildPrayerCard(PrayerTimeEntry entry, string nextRemainingText)
    {
        SymbolRegular icon = entry.Name switch
        {
            PrayerName.Fajr => SymbolRegular.WeatherMoon24,
            PrayerName.Sunrise => SymbolRegular.WeatherSunnyLow24,
            PrayerName.Dhuhr => SymbolRegular.WeatherSunny24,
            PrayerName.Asr => SymbolRegular.WeatherPartlyCloudyDay24,
            PrayerName.Maghrib => SymbolRegular.WeatherSunnyLow24,
            PrayerName.Isha => SymbolRegular.WeatherMoon24,
            _ => SymbolRegular.Clock24
        };

        string statusLabel;
        string subtitle;
        if (entry.IsNext)
        {
            statusLabel = "Sıradaki";
            subtitle = nextRemainingText;
        }
        else if (entry.IsCurrent)
        {
            statusLabel = "Şu An";
            subtitle = "Aktif vakit";
        }
        else if (entry.IsPassed)
        {
            statusLabel = "Geçti";
            subtitle = "Tamamlandı";
        }
        else
        {
            statusLabel = "Yaklaşan";
            subtitle = "Bugün";
        }

        return new PrayerCardItem(
            entry.Name,
            entry.DisplayName,
            entry.FormattedTime,
            icon,
            statusLabel,
            subtitle,
            entry.IsCurrent,
            entry.IsNext,
            entry.IsPassed);
    }

    private static string FindTime(PrayerTimesDaySchedule day, PrayerName name) =>
        day.Entries.FirstOrDefault(e => e.Name == name)?.FormattedTime ?? "--:--";

    private void OnExternalSettingsChanged()
    {
        if (disposed)
        {
            return;
        }

        if (System.Windows.Application.Current?.Dispatcher is { } dispatcher)
        {
            _ = dispatcher.InvokeAsync(() => Refresh());
        }
        else
        {
            Refresh();
        }
    }

    private void OnExternalTrackingChanged()
    {
        if (disposed)
        {
            return;
        }

        if (System.Windows.Application.Current?.Dispatcher is { } dispatcher)
        {
            _ = dispatcher.InvokeAsync(async () => await RefreshTrackingAsync());
        }
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        countdownTimer?.Stop();
        prayerTimesService.SettingsChanged -= OnExternalSettingsChanged;
        if (prayerTrackingService is not null)
        {
            prayerTrackingService.TrackingChanged -= OnExternalTrackingChanged;
        }
    }
}
