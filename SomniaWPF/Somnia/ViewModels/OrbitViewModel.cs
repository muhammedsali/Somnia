using System.Windows;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SomniaWPF.Somnia.Contracts;
using SomniaWPF.Somnia.Data;
using SomniaWPF.Somnia.Services;
using SomniaWPF.Somnia.Services.Interfaces;
using SomniaWPF.Somnia.Sync.Interfaces;

namespace SomniaWPF.Somnia.ViewModels;

// Ana Sayfa'da her yüklü modülü canlı durum özetiyle gösteren kart modeli.
// Card display model representing each installed module with live database status on Home.
public sealed record DashboardModuleCard(
    string Id,
    string Name,
    string Category,
    string LiveStatus,
    string Icon);

// Jarvis Tarzı Kişisel Komuta Merkezi (Ana Sayfa) ViewModel'i.
// ViewModel for the Jarvis-style Personal Command Center (Home page).
public partial class OrbitViewModel : ObservableObject, IDisposable
{
    private const int UpcomingCalendarDays = 6;

    private readonly OrbitService orbitService;
    private readonly NotesService notesService;
    private readonly FinanceService financeService;
    private readonly WaterService waterService;
    private readonly TasksService tasksService;
    private readonly CalendarService calendarService;
    private readonly IFocusService? focusService;
    private readonly IHabitsService? habitsService;
    private readonly IQuickLinksService? quickLinksService;
    private readonly IPrayerTimesService? prayerTimesService;
    private readonly IPrayerTrackingService? prayerTrackingService;
    private readonly IGoogleAuthService? googleAuthService;
    private readonly IGoogleSyncCoordinator? googleSyncCoordinator;
    private readonly IMediaSessionBridge? mediaSessionBridge;
    private readonly Func<DateTime> clock;
    private bool disposed;

    public OrbitViewModel(
        OrbitService orbitService,
        NotesService notesService,
        FinanceService financeService,
        WaterService waterService,
        TasksService tasksService,
        CalendarService calendarService,
        IFocusService? focusService = null,
        IHabitsService? habitsService = null,
        IQuickLinksService? quickLinksService = null,
        IGoogleAuthService? googleAuthService = null,
        IGoogleSyncCoordinator? googleSyncCoordinator = null,
        IMediaSessionBridge? mediaSessionBridge = null,
        Func<DateTime>? clock = null,
        IPrayerTimesService? prayerTimesService = null,
        IPrayerTrackingService? prayerTrackingService = null)
    {
        this.orbitService = orbitService;
        this.notesService = notesService;
        this.financeService = financeService;
        this.waterService = waterService;
        this.tasksService = tasksService;
        this.calendarService = calendarService;
        this.focusService = focusService;
        this.habitsService = habitsService;
        this.quickLinksService = quickLinksService;
        this.prayerTimesService = prayerTimesService;
        this.prayerTrackingService = prayerTrackingService;
        this.googleAuthService = googleAuthService;
        this.googleSyncCoordinator = googleSyncCoordinator;
        this.mediaSessionBridge = mediaSessionBridge;
        this.clock = clock ?? (() => DateTime.Now);

        DateTime now = this.clock();
        GreetingTitle = SomniaFormatters.BuildGreeting(now);
        DailyBriefing = SomniaFormatters.BuildDailyBriefing(now, 0, 0, 0, SomniaDefaults.InitialWaterTargetMl);

        if (this.mediaSessionBridge is not null)
        {
            this.mediaSessionBridge.SessionChanged += OnMediaSessionChanged;
            RefreshMediaSnapshot();
        }

        if (this.prayerTimesService is not null)
        {
            this.prayerTimesService.SettingsChanged += OnPrayerSettingsChanged;
            RefreshPrayerSnapshot();
        }

        if (this.prayerTrackingService is not null)
        {
            this.prayerTrackingService.TrackingChanged += OnPrayerTrackingChanged;
        }
    }

    [ObservableProperty]
    private string greetingTitle = string.Empty;

    [ObservableProperty]
    private string dailyBriefing = string.Empty;

    [ObservableProperty]
    private OrbitOverview? orbit;

    [ObservableProperty]
    private bool orbitAvailable;

    [ObservableProperty]
    private IReadOnlyList<DashboardModuleCard> activeModuleCards = [];

    [ObservableProperty]
    private int? notesCount;

    [ObservableProperty]
    private int pinnedNotesCount;

    [ObservableProperty]
    private bool notesAvailable;

    [ObservableProperty]
    private decimal? financeIncome;

    [ObservableProperty]
    private decimal? financeExpense;

    [ObservableProperty]
    private decimal? financeBalance;

    [ObservableProperty]
    private string financeBreakdownText = string.Empty;

    [ObservableProperty]
    private bool financeAvailable;

    [ObservableProperty]
    private int? waterIntakeMl;

    [ObservableProperty]
    private int? waterTargetMl;

    [ObservableProperty]
    private double waterProgressPercent;

    [ObservableProperty]
    private string waterPercentLabel = "%0";

    [ObservableProperty]
    private bool waterAvailable;

    [ObservableProperty]
    private int? pendingTaskCount;

    [ObservableProperty]
    private int completedTaskCount;

    [ObservableProperty]
    private int totalTaskCount;

    [ObservableProperty]
    private double taskCompletionPercent;

    [ObservableProperty]
    private string taskCompletionLabel = "%0 tamamlandı";

    [ObservableProperty]
    private bool tasksAvailable;

    [ObservableProperty]
    private int? upcomingEventCount;

    [ObservableProperty]
    private int todayEventCount;

    [ObservableProperty]
    private DateOnly? upcomingRangeStart;

    [ObservableProperty]
    private DateOnly? upcomingRangeEnd;

    [ObservableProperty]
    private string upcomingRangeText = string.Empty;

    [ObservableProperty]
    private bool calendarAvailable;

    [ObservableProperty]
    private int todayFocusMinutes;

    [ObservableProperty]
    private int todayFocusSessions;

    [ObservableProperty]
    private int habitsCompletedToday;

    [ObservableProperty]
    private int habitsTotalCount;

    [ObservableProperty]
    private int quickLinksCount;

    // Ana sayfadaki Ezan Vakitleri modül kartının canlı özet metni. // Live summary text for the Prayer Times card on Home.
    [ObservableProperty]
    private string prayerLiveStatus = "Vakitler hazır";

    // Ana sayfadaki hızlı 5 vakit namaz takip şeridi özellikleri. // Home quick 5-prayer tracking bar properties.
    [ObservableProperty]
    private IReadOnlyList<OrbitQuickPrayerChip> todayPrayerChips = [];

    [ObservableProperty]
    private int todayPrayersCompleted;

    [ObservableProperty]
    private string todayPrayerProgressLabel = "0 / 5";

    [ObservableProperty]
    private string todayPrayerNextSummary = string.Empty;

    [ObservableProperty]
    private bool showHomePrayerBar;

    [ObservableProperty]
    private bool isGoogleConnected;

    [ObservableProperty]
    private bool isSyncingGoogle;

    public bool CanSyncGoogle => !IsSyncingGoogle;

    partial void OnIsSyncingGoogleChanged(bool value) =>
        OnPropertyChanged(nameof(CanSyncGoogle));

    [ObservableProperty]
    private string statusMessage = string.Empty;

    [ObservableProperty]
    private bool hasStatusMessage;

    [ObservableProperty]
    private bool isErrorStatus;

    // "Şu An Çalıyor" mini medya kartı özellikleri. // "Now Playing" mini media card properties.
    [ObservableProperty]
    private bool hasActiveMedia;

    [ObservableProperty]
    private bool isMediaPlaying;

    [ObservableProperty]
    private string mediaTitle = string.Empty;

    [ObservableProperty]
    private string mediaArtist = string.Empty;

    [ObservableProperty]
    private string mediaSourceApp = string.Empty;

    [ObservableProperty]
    private ImageSource? mediaThumbnail;

    [ObservableProperty]
    private bool isLoading;

    [ObservableProperty]
    private bool hasSummaryErrors;

    public event Action<SomniaPageKey>? NavigationRequested;

    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        IsLoading = true;
        Orbit = null;
        OrbitAvailable = false;
        NotesCount = null;
        NotesAvailable = false;
        FinanceIncome = null;
        FinanceExpense = null;
        FinanceBalance = null;
        FinanceAvailable = false;
        WaterIntakeMl = null;
        WaterTargetMl = null;
        WaterAvailable = false;
        PendingTaskCount = null;
        TasksAvailable = false;
        UpcomingEventCount = null;
        UpcomingRangeStart = null;
        UpcomingRangeEnd = null;
        CalendarAvailable = false;

        DateTime localNow = clock();
        DateOnly today = DateOnly.FromDateTime(localNow.Date);
        DateOnly rangeEnd = today.AddDays(UpcomingCalendarDays);
        GreetingTitle = SomniaFormatters.BuildGreeting(localNow);

        try
        {
            await LoadSummaryAsync(
                () => orbitService.GetOrbitAsync(cancellationToken),
                result =>
                {
                    Orbit = result;
                    OrbitAvailable = true;
                },
                () => OrbitAvailable = false,
                cancellationToken);

            await LoadSummaryAsync(
                () => notesService.GetWorkspaceAsync(cancellationToken),
                result =>
                {
                    NotesCount = result.Notes.Count;
                    PinnedNotesCount = result.Notes.Count(note => note.IsPinned && !note.IsArchived);
                    NotesAvailable = true;
                },
                () =>
                {
                    NotesCount = null;
                    PinnedNotesCount = 0;
                },
                cancellationToken);

            await LoadSummaryAsync(
                () => financeService.GetOverviewAsync(today.Year, today.Month, cancellationToken),
                result =>
                {
                    FinanceIncome = result.Income;
                    FinanceExpense = result.Expense;
                    FinanceBalance = result.Balance;
                    FinanceBreakdownText =
                        $"Gelir {SomniaFormatters.FormatCurrency(result.Income, compact: true)} • Gider {SomniaFormatters.FormatCurrency(result.Expense, compact: true)}";
                    FinanceAvailable = true;
                },
                () =>
                {
                    FinanceIncome = null;
                    FinanceExpense = null;
                    FinanceBalance = null;
                    FinanceBreakdownText = string.Empty;
                },
                cancellationToken);

            await LoadSummaryAsync(
                () => waterService.GetOverviewAsync(today, cancellationToken),
                result =>
                {
                    WaterIntakeMl = result.TotalMl;
                    WaterTargetMl = result.TargetMl;
                    double percent = result.TargetMl > 0
                        ? Math.Clamp(Math.Round((double)result.TotalMl * 100d / result.TargetMl, 0), 0, 100)
                        : 0;
                    WaterProgressPercent = percent;
                    WaterPercentLabel = $"%{(int)percent}";
                    WaterAvailable = true;
                },
                () =>
                {
                    WaterIntakeMl = null;
                    WaterTargetMl = null;
                    WaterProgressPercent = 0;
                    WaterPercentLabel = "%0";
                },
                cancellationToken);

            await LoadSummaryAsync(
                () => tasksService.GetTasksAsync(TaskFilter.All, cancellationToken),
                result =>
                {
                    TotalTaskCount = result.Count;
                    CompletedTaskCount = result.Count(task => task.IsCompleted);
                    PendingTaskCount = TotalTaskCount - CompletedTaskCount;
                    TaskCompletionPercent = TotalTaskCount > 0
                        ? Math.Round((double)CompletedTaskCount * 100d / TotalTaskCount, 0)
                        : 0;
                    TaskCompletionLabel = TotalTaskCount > 0
                        ? $"%{(int)TaskCompletionPercent} tamamlandı ({CompletedTaskCount}/{TotalTaskCount})"
                        : "Henüz görev yok";
                    TasksAvailable = true;
                },
                () =>
                {
                    PendingTaskCount = null;
                    CompletedTaskCount = 0;
                    TotalTaskCount = 0;
                    TaskCompletionPercent = 0;
                },
                cancellationToken);

            await LoadSummaryAsync(
                () => calendarService.GetOccurrencesAsync(today, rangeEnd, cancellationToken),
                result =>
                {
                    UpcomingEventCount = result.Count;
                    TodayEventCount = result.Count(item => DateOnly.FromDateTime(item.StartAt) == today);
                    UpcomingRangeStart = today;
                    UpcomingRangeEnd = rangeEnd;
                    UpcomingRangeText = SomniaFormatters.FormatDateRange(today, rangeEnd);
                    CalendarAvailable = true;
                },
                () =>
                {
                    UpcomingEventCount = null;
                    TodayEventCount = 0;
                    UpcomingRangeStart = null;
                    UpcomingRangeEnd = null;
                    UpcomingRangeText = string.Empty;
                },
                cancellationToken);

            // İsteğe bağlı yerli modüllerin canlı istatistiklerini çek. // Load live stats for optional native modules.
            if (focusService is not null)
            {
                await LoadSummaryAsync(
                    () => focusService.GetOverviewAsync(today, cancellationToken),
                    result =>
                    {
                        TodayFocusMinutes = result.TodayMinutes;
                        TodayFocusSessions = result.TodaySessionCount;
                    },
                    () =>
                    {
                        TodayFocusMinutes = 0;
                        TodayFocusSessions = 0;
                    },
                    cancellationToken);
            }

            if (habitsService is not null)
            {
                await LoadSummaryAsync(
                    () => habitsService.GetOverviewAsync(today, cancellationToken),
                    result =>
                    {
                        HabitsCompletedToday = result.CompletedToday;
                        HabitsTotalCount = result.TotalHabits;
                    },
                    () =>
                    {
                        HabitsCompletedToday = 0;
                        HabitsTotalCount = 0;
                    },
                    cancellationToken);
            }

            if (quickLinksService is not null)
            {
                await LoadSummaryAsync(
                    () => quickLinksService.GetAllAsync(cancellationToken),
                    result => QuickLinksCount = result.Count,
                    () => QuickLinksCount = 0,
                    cancellationToken);
            }

            if (googleAuthService is not null)
            {
                await LoadSummaryAsync(
                    () => googleAuthService.GetStatusAsync(cancellationToken),
                    status => IsGoogleConnected = status.IsConnected,
                    () => IsGoogleConnected = false,
                    cancellationToken);
            }

            if (prayerTrackingService is not null)
            {
                await LoadSummaryAsync(
                    () => prayerTrackingService.GetDaySummaryAsync(today, cancellationToken),
                    daySummary => ApplyHomePrayerTracking(daySummary),
                    () =>
                    {
                        TodayPrayersCompleted = 0;
                        TodayPrayerProgressLabel = "0 / 5";
                        TodayPrayerChips = [];
                        ShowHomePrayerBar = false;
                    },
                    cancellationToken);
            }

            // Canlı Jarvis özet cümlesini gerçek veritabanı metriklerinden oluştur.
            // Build live Jarvis daily briefing directly from persisted SQLite metrics.
            DailyBriefing = SomniaFormatters.BuildDailyBriefing(
                localNow,
                PendingTaskCount ?? 0,
                TodayEventCount,
                WaterIntakeMl ?? 0,
                WaterTargetMl ?? SomniaDefaults.InitialWaterTargetMl);

            RefreshPrayerSnapshot();
            RebuildActiveModuleCards();
            RefreshMediaSnapshot();
        }
        finally
        {
            IsLoading = false;
            HasSummaryErrors = !(
                OrbitAvailable &&
                NotesAvailable &&
                FinanceAvailable &&
                WaterAvailable &&
                TasksAvailable &&
                CalendarAvailable);
        }
    }

    // Hızlı aksiyon: Ana Sayfa'dan tek tıkla günün namaz vaktini kılındı/kılınmadı işaretler.
    // Quick action: toggles today's prayer completion directly from the Home dashboard.
    [RelayCommand]
    private async Task ToggleHomePrayerAsync(DailyPrayerSlot slot)
    {
        if (prayerTrackingService is null)
        {
            return;
        }

        DateOnly today = DateOnly.FromDateTime(clock());
        await prayerTrackingService.TogglePrayerAsync(today, slot, today);
        PrayerDaySummary updated = await prayerTrackingService.GetDaySummaryAsync(today);
        ApplyHomePrayerTracking(updated);
        RefreshPrayerSnapshot();
        RebuildActiveModuleCards();
    }

    // Hızlı aksiyon: +250 ml Su ekler ve göstergeyi anında yeniler. // Quick action: adds 250 ml water and refreshes UI immediately.
    [RelayCommand]
    private async Task QuickAddWaterAsync()
    {
        try
        {
            await waterService.AddIntakeAsync(250, "Bardak", DateTimeOffset.Now);
            StatusMessage = "+250 ml su tüketimi kaydedildi.";
            IsErrorStatus = false;
            HasStatusMessage = true;
            await RefreshAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Su kaydı eklenemedi: {ex.Message}";
            IsErrorStatus = true;
            HasStatusMessage = true;
        }
    }

    // Hızlı aksiyon: Google senkronizasyonunu başlatır veya bağlı değilse ayar ekranına yönlendirir.
    // Quick action: runs two-way Google sync if connected, otherwise navigates to Google Integration setup.
    [RelayCommand]
    private async Task SyncGoogleAsync()
    {
        if (googleSyncCoordinator is null || !IsGoogleConnected)
        {
            NavigationRequested?.Invoke(SomniaPageKey.LocalData);
            return;
        }

        if (IsSyncingGoogle)
        {
            return;
        }

        IsSyncingGoogle = true;
        try
        {
            GoogleSyncReport report = await googleSyncCoordinator.SyncNowAsync();
            StatusMessage = report.SummaryMessage;
            IsErrorStatus = !report.OverallSuccess;
            HasStatusMessage = true;
            await RefreshAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Google senkronizasyonu başarısız: {ex.Message}";
            IsErrorStatus = true;
            HasStatusMessage = true;
        }
        finally
        {
            IsSyncingGoogle = false;
        }
    }

    [RelayCommand]
    private async Task MediaPreviousAsync()
    {
        if (mediaSessionBridge is not null)
        {
            await mediaSessionBridge.SkipPreviousAsync();
        }
    }

    [RelayCommand]
    private async Task MediaTogglePlayPauseAsync()
    {
        if (mediaSessionBridge is not null)
        {
            await mediaSessionBridge.TogglePlayPauseAsync();
        }
    }

    [RelayCommand]
    private async Task MediaNextAsync()
    {
        if (mediaSessionBridge is not null)
        {
            await mediaSessionBridge.SkipNextAsync();
        }
    }

    [RelayCommand]
    private async Task MediaOpenPlayerAsync()
    {
        if (mediaSessionBridge is not null)
        {
            await mediaSessionBridge.OpenPlayerAsync();
        }
    }

    [RelayCommand]
    private async Task RemoveModuleAsync(string moduleId)
    {
        try
        {
            await orbitService.SetInstalledAsync(moduleId, false);
            await RefreshAsync();
        }
        catch (Exception)
        {
            OrbitAvailable = false;
            HasSummaryErrors = true;
        }
    }

    [RelayCommand(CanExecute = nameof(CanOpenModule))]
    private void OpenModule(string moduleId)
    {
        if (SomniaModuleCatalog.TryGetPageKey(moduleId, out SomniaPageKey pageKey))
        {
            NavigationRequested?.Invoke(pageKey);
        }
    }

    [RelayCommand]
    private void OpenPage(SomniaPageKey pageKey) =>
        NavigationRequested?.Invoke(pageKey);

    public async Task SaveQuickNoteAsync(NoteDraft draft, CancellationToken cancellationToken = default)
    {
        await notesService.CreateNoteAsync(draft, cancellationToken);
        StatusMessage = $"\"{draft.Title}\" notu kaydedildi.";
        IsErrorStatus = false;
        HasStatusMessage = true;
        await RefreshAsync(cancellationToken);
    }

    public async Task SaveQuickTaskAsync(TaskDraft draft, CancellationToken cancellationToken = default)
    {
        await tasksService.CreateAsync(draft, cancellationToken);
        StatusMessage = $"\"{draft.Title}\" görevi eklendi.";
        IsErrorStatus = false;
        HasStatusMessage = true;
        await RefreshAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<NoteFolderSummary>> GetNoteFoldersAsync(CancellationToken cancellationToken = default)
    {
        NotesWorkspace workspace = await notesService.GetWorkspaceAsync(cancellationToken);
        return workspace.Folders;
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        if (mediaSessionBridge is not null)
        {
            mediaSessionBridge.SessionChanged -= OnMediaSessionChanged;
            mediaSessionBridge.Dispose();
        }

        if (prayerTimesService is not null)
        {
            prayerTimesService.SettingsChanged -= OnPrayerSettingsChanged;
        }

        if (prayerTrackingService is not null)
        {
            prayerTrackingService.TrackingChanged -= OnPrayerTrackingChanged;
        }
    }

    private static bool CanOpenModule(string moduleId) =>
        SomniaModuleCatalog.TryGetPageKey(moduleId, out _);

    private void RebuildActiveModuleCards()
    {
        if (Orbit is null)
        {
            ActiveModuleCards = [];
            return;
        }

        ActiveModuleCards = Orbit.InstalledModules
            .Select(module => new DashboardModuleCard(
                module.Id,
                SomniaModuleCatalog.Find(module.Id)?.DefaultName ?? module.Name,
                SomniaModuleCatalog.GetCategory(module.Id),
                BuildLiveStatusForModule(module.Id),
                module.Icon))
            .ToArray();
    }

    private string BuildLiveStatusForModule(string moduleId) =>
        moduleId.ToLowerInvariant() switch
        {
            "notes" => NotesAvailable
                ? (NotesCount == 0 ? "Henüz not yok" : $"{NotesCount} not • {PinnedNotesCount} sabitli")
                : "Hazır",
            "tasks" => TasksAvailable
                ? (PendingTaskCount == 0 ? "Tüm görevler tamamlandı" : $"{PendingTaskCount} bekleyen görev")
                : "Hazır",
            "calendar" => CalendarAvailable
                ? (TodayEventCount > 0
                    ? $"Bugün {TodayEventCount} etkinlik"
                    : (UpcomingEventCount > 0 ? $"Bu hafta {UpcomingEventCount} etkinlik" : "Bu hafta takvim sakin"))
                : "Hazır",
            "finance" => FinanceAvailable
                ? $"Bu ay {SomniaFormatters.FormatCurrency(FinanceBalance ?? 0m, compact: true)}"
                : "Hazır",
            "water" => WaterAvailable
                ? $"{WaterIntakeMl ?? 0} / {WaterTargetMl ?? SomniaDefaults.InitialWaterTargetMl} ml ({WaterPercentLabel})"
                : "Hazır",
            "focus" => TodayFocusMinutes > 0
                ? $"Bugün {TodayFocusMinutes} dk • {TodayFocusSessions} oturum"
                : "Odaklanmaya hazır",
            "habits" => HabitsTotalCount > 0
                ? $"Bugün {HabitsCompletedToday} / {HabitsTotalCount} tamamlandı"
                : "Henüz alışkanlık yok",
            "quicklinks" => QuickLinksCount > 0
                ? $"{QuickLinksCount} kısayol hazır"
                : "Kısayol eklemeye hazır",
            "prayer" => PrayerLiveStatus,
            _ => "Aktif"
        };

    private void OnPrayerSettingsChanged()
    {
        if (Application.Current?.Dispatcher is { } dispatcher)
        {
            dispatcher.InvokeAsync(() =>
            {
                RefreshPrayerSnapshot();
                RebuildActiveModuleCards();
            });
        }
        else
        {
            RefreshPrayerSnapshot();
            RebuildActiveModuleCards();
        }
    }

    private void RefreshPrayerSnapshot()
    {
        if (prayerTimesService is null)
        {
            PrayerLiveStatus = prayerTrackingService is not null
                ? $"Bugün {TodayPrayersCompleted}/5 kılındı"
                : "Ezan vakitlerini görüntüle";
            TodayPrayerNextSummary = string.Empty;
            return;
        }

        try
        {
            PrayerTimesSnapshot snapshot = prayerTimesService.GetSnapshot(clock());
            string nextSummary = $"{snapshot.NextPrayer.DisplayName} {snapshot.NextPrayer.FormattedTime} • {snapshot.CompactRemainingText}";
            TodayPrayerNextSummary = nextSummary;
            PrayerLiveStatus = prayerTrackingService is not null
                ? $"{TodayPrayersCompleted}/5 kılındı • {snapshot.NextPrayer.DisplayName} {snapshot.NextPrayer.FormattedTime}"
                : nextSummary;
        }
        catch
        {
            PrayerLiveStatus = "Ezan vakitlerini görüntüle";
            TodayPrayerNextSummary = string.Empty;
        }
    }

    private void ApplyHomePrayerTracking(PrayerDaySummary daySummary)
    {
        bool prayerModuleInstalled = Orbit is null ||
            Orbit.InstalledModules.Any(m => m.Id.Equals("prayer", StringComparison.OrdinalIgnoreCase));

        PrayerTimesSnapshot? snapshot = null;
        if (prayerTimesService is not null)
        {
            try
            {
                snapshot = prayerTimesService.GetSnapshot(clock());
            }
            catch
            {
                snapshot = null;
            }
        }

        TodayPrayersCompleted = daySummary.CompletedCount;
        TodayPrayerProgressLabel = $"{daySummary.CompletedCount} / 5";
        ShowHomePrayerBar = prayerModuleInstalled;

        TodayPrayerChips = daySummary.Slots
            .Select(slotRecord =>
            {
                PrayerName prayerName = PrayerTrackingMetadata.ToPrayerName(slotRecord.Slot);
                PrayerTimeEntry? entry = snapshot?.TodayEntries.FirstOrDefault(e => e.Name == prayerName);
                return new OrbitQuickPrayerChip(
                    slotRecord.Slot,
                    PrayerTrackingMetadata.GetDisplayName(slotRecord.Slot),
                    entry?.FormattedTime ?? "--:--",
                    slotRecord.Status,
                    entry?.IsCurrent ?? false,
                    entry?.IsNext ?? false);
            })
            .ToArray();
    }

    private void OnPrayerTrackingChanged()
    {
        if (disposed || prayerTrackingService is null)
        {
            return;
        }

        async Task ReloadAsync()
        {
            try
            {
                PrayerDaySummary summary = await prayerTrackingService.GetDaySummaryAsync(DateOnly.FromDateTime(clock()));
                ApplyHomePrayerTracking(summary);
                RefreshPrayerSnapshot();
                RebuildActiveModuleCards();
            }
            catch
            {
                // Arka plan yenileme hatalarını sessizce yok say. // Ignore transient background refresh errors.
            }
        }

        if (Application.Current?.Dispatcher is { } dispatcher)
        {
            _ = dispatcher.InvokeAsync(ReloadAsync);
        }
        else
        {
            _ = ReloadAsync();
        }
    }

    private void OnMediaSessionChanged()
    {
        if (Application.Current?.Dispatcher is { } dispatcher)
        {
            dispatcher.InvokeAsync(RefreshMediaSnapshot);
        }
        else
        {
            RefreshMediaSnapshot();
        }
    }

    private void RefreshMediaSnapshot()
    {
        if (mediaSessionBridge is null)
        {
            HasActiveMedia = false;
            return;
        }

        MediaSessionSnapshot snapshot = mediaSessionBridge.GetCurrentSnapshot();
        HasActiveMedia = snapshot.HasActiveSession;
        IsMediaPlaying = snapshot.IsPlaying;
        MediaTitle = snapshot.Title;
        MediaArtist = snapshot.Artist;
        MediaSourceApp = snapshot.SourceAppName;
        MediaThumbnail = snapshot.Thumbnail;
    }

    private static async Task LoadSummaryAsync<T>(
        Func<Task<T>> load,
        Action<T> accept,
        Action reject,
        CancellationToken cancellationToken)
    {
        try
        {
            accept(await load());
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            reject();
        }
    }
}
