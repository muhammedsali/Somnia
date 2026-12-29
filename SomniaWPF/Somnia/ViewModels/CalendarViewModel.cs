// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SomniaWPF.Somnia.Contracts;
using SomniaWPF.Somnia.Services;
using SomniaWPF.Somnia.Services.Interfaces;

namespace SomniaWPF.Somnia.ViewModels;

// Outlook tarzı Takvim sayfası ViewModel'i: Aylık/Haftalık/Çalışma Haftası/Gün görünümleri,
// sol mini takvim + 12 aylık yıl seçici ve kayar etkinlik düzenleyici.
// Outlook-style Calendar ViewModel: Month/Week/WorkWeek/Day views, mini calendar + 12-month year picker, and slide-over editor.
public partial class CalendarViewModel : ObservableObject
{
    private const int MaxVisibleEventsPerMonthCell = 3;

    private readonly CalendarService calendarService;
    private readonly ICalendarGridCalculator gridCalculator;
    private readonly Func<DateTime> clock;
    private IReadOnlyList<CalendarOccurrence> loadedRangeOccurrences = [];

    public CalendarViewModel(
        CalendarService calendarService,
        ICalendarGridCalculator? gridCalculator = null,
        Func<DateTime>? clock = null)
    {
        this.calendarService = calendarService ?? throw new ArgumentNullException(nameof(calendarService));
        this.gridCalculator = gridCalculator ?? new CalendarGridCalculator();
        this.clock = clock ?? (() => DateTime.Now);

        DateOnly today = DateOnly.FromDateTime(this.clock());
        selectedDate = today;
        weekStartDate = this.gridCalculator.GetMondayOfWeek(today);
        displayYear = today.Year;
        displayMonth = today.Month;
        miniCalendarYear = today.Year;
        miniCalendarMonth = today.Month;
    }

    // Mevcut geriye dönük uyumlu özellikler. // Backward-compatible properties.
    [ObservableProperty]
    private IReadOnlyList<CalendarOccurrence> occurrences = [];

    [ObservableProperty]
    private DateOnly weekStartDate;

    [ObservableProperty]
    private string weekRangeDisplay = string.Empty;

    [ObservableProperty]
    private bool isEditing;

    public Guid? EditingEventId { get; private set; }

    // --- Outlook Görünüm Modu (Gün / Çalışma Haftası / Hafta / Ay) ---
    [ObservableProperty]
    private CalendarDisplayMode displayMode = CalendarDisplayMode.Month;

    public bool IsDayMode => DisplayMode == CalendarDisplayMode.Day;

    public bool IsWorkWeekMode => DisplayMode == CalendarDisplayMode.WorkWeek;

    public bool IsWeekMode => DisplayMode == CalendarDisplayMode.Week;

    public bool IsMonthMode => DisplayMode == CalendarDisplayMode.Month;

    public bool IsColumnMode => DisplayMode != CalendarDisplayMode.Month;

    public int ColumnModeColumns => DisplayMode switch
    {
        CalendarDisplayMode.Day => 1,
        CalendarDisplayMode.WorkWeek => 5,
        _ => 7
    };

    partial void OnDisplayModeChanged(CalendarDisplayMode value)
    {
        OnPropertyChanged(nameof(IsDayMode));
        OnPropertyChanged(nameof(IsWorkWeekMode));
        OnPropertyChanged(nameof(IsWeekMode));
        OnPropertyChanged(nameof(IsMonthMode));
        OnPropertyChanged(nameof(IsColumnMode));
        OnPropertyChanged(nameof(ColumnModeColumns));
    }

    [ObservableProperty]
    private DateOnly selectedDate;

    [ObservableProperty]
    private int displayYear;

    [ObservableProperty]
    private int displayMonth;

    [ObservableProperty]
    private string headerTitle = string.Empty;

    // --- Sol Mini Takvim + 12 Aylık Yıl Seçici (Left Mini Calendar + Year/Month Picker) ---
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

    // --- Aylık Izgara ve Gün/Hafta Sütunları (Month Grid & Column Views) ---
    [ObservableProperty]
    private IReadOnlyList<CalendarMonthCellItem> monthCells = [];

    [ObservableProperty]
    private int monthGridRowCount = 5;

    [ObservableProperty]
    private IReadOnlyList<CalendarDayColumnItem> dayColumns = [];

    // --- Seçili Gün Ajandası ve Tür Filtreleri (Selected Day Agenda & Category Filters) ---
    [ObservableProperty]
    private string selectedDayHeading = string.Empty;

    [ObservableProperty]
    private IReadOnlyList<CalendarOccurrence> selectedDayEvents = [];

    [ObservableProperty]
    private bool showMeetings = true;

    [ObservableProperty]
    private bool showFocusBlocks = true;

    [ObservableProperty]
    private bool showRoutines = true;

    partial void OnShowMeetingsChanged(bool value) => RebuildViewsFromCache();

    partial void OnShowFocusBlocksChanged(bool value) => RebuildViewsFromCache();

    partial void OnShowRoutinesChanged(bool value) => RebuildViewsFromCache();

    // --- Kayar Etkinlik Düzenleyici Paneli (Slide-Over Event Editor Drawer) ---
    [ObservableProperty]
    private bool isEditorOpen;

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        DateOnly today = DateOnly.FromDateTime(clock());
        (DateOnly rangeFrom, DateOnly rangeThrough) = ResolveFetchRange();

        // Sol mini takvim göstergeleri için mini takvim aralığını da kapsayacak şekilde tek sorguda çek.
        // Expand query bounds to also include the mini calendar month so event dots render accurately.
        CalendarMonthGridBounds miniBounds = gridCalculator.GetMonthGridBounds(MiniCalendarYear, MiniCalendarMonth);
        DateOnly fetchFrom = rangeFrom < miniBounds.GridStart ? rangeFrom : miniBounds.GridStart;
        DateOnly fetchThrough = rangeThrough > miniBounds.GridEnd ? rangeThrough : miniBounds.GridEnd;

        loadedRangeOccurrences = await calendarService.GetOccurrencesAsync(
            fetchFrom,
            fetchThrough,
            cancellationToken);

        DateOnly weekEnd = WeekStartDate.AddDays(6);
        WeekRangeDisplay = SomniaFormatters.FormatDateRange(WeekStartDate, weekEnd);
        HeaderTitle = BuildHeaderTitle();
        MiniCalendarHeaderText = IsMiniMonthPickerOpen
            ? MiniCalendarYear.ToString(CultureInfo.InvariantCulture)
            : gridCalculator.FormatMonthYearTitle(MiniCalendarYear, MiniCalendarMonth);

        RebuildViewsFromCache(today);
    }

    [RelayCommand]
    private async Task SelectDisplayModeAsync(CalendarDisplayMode mode)
    {
        DisplayMode = mode;
        WeekStartDate = gridCalculator.GetMondayOfWeek(SelectedDate);
        DisplayYear = SelectedDate.Year;
        DisplayMonth = SelectedDate.Month;
        await LoadAsync();
    }

    [RelayCommand]
    private async Task NavigatePreviousAsync()
    {
        switch (DisplayMode)
        {
            case CalendarDisplayMode.Day:
                SelectedDate = SelectedDate.AddDays(-1);
                SyncMonthAndWeekFromSelected();
                break;
            case CalendarDisplayMode.WorkWeek:
            case CalendarDisplayMode.Week:
                SelectedDate = SelectedDate.AddDays(-7);
                SyncMonthAndWeekFromSelected();
                break;
            default:
                DateOnly prevMonth = new DateOnly(DisplayYear, DisplayMonth, 1).AddMonths(-1);
                DisplayYear = prevMonth.Year;
                DisplayMonth = prevMonth.Month;
                MiniCalendarYear = prevMonth.Year;
                MiniCalendarMonth = prevMonth.Month;
                SelectedDate = new DateOnly(prevMonth.Year, prevMonth.Month, Math.Min(SelectedDate.Day, DateTime.DaysInMonth(prevMonth.Year, prevMonth.Month)));
                WeekStartDate = gridCalculator.GetMondayOfWeek(SelectedDate);
                break;
        }

        await LoadAsync();
    }

    [RelayCommand]
    private async Task NavigateNextAsync()
    {
        switch (DisplayMode)
        {
            case CalendarDisplayMode.Day:
                SelectedDate = SelectedDate.AddDays(1);
                SyncMonthAndWeekFromSelected();
                break;
            case CalendarDisplayMode.WorkWeek:
            case CalendarDisplayMode.Week:
                SelectedDate = SelectedDate.AddDays(7);
                SyncMonthAndWeekFromSelected();
                break;
            default:
                DateOnly nextMonth = new DateOnly(DisplayYear, DisplayMonth, 1).AddMonths(1);
                DisplayYear = nextMonth.Year;
                DisplayMonth = nextMonth.Month;
                MiniCalendarYear = nextMonth.Year;
                MiniCalendarMonth = nextMonth.Month;
                SelectedDate = new DateOnly(nextMonth.Year, nextMonth.Month, Math.Min(SelectedDate.Day, DateTime.DaysInMonth(nextMonth.Year, nextMonth.Month)));
                WeekStartDate = gridCalculator.GetMondayOfWeek(SelectedDate);
                break;
        }

        await LoadAsync();
    }

    [RelayCommand]
    private async Task GoTodayAsync() => await GoToTodayAsync();

    // Sol mini takvimde "Aralık 2026" <-> "2027 (Oca..Ara)" 12 ay seçici arasında geçiş yapar.
    // Flips the left mini calendar between day grid and 12-month year picker (matching Outlook).
    [RelayCommand]
    private void ToggleMiniMonthPicker()
    {
        IsMiniMonthPickerOpen = !IsMiniMonthPickerOpen;
        MiniCalendarHeaderText = IsMiniMonthPickerOpen
            ? MiniCalendarYear.ToString(CultureInfo.InvariantCulture)
            : gridCalculator.FormatMonthYearTitle(MiniCalendarYear, MiniCalendarMonth);
        RebuildMiniCalendar(DateOnly.FromDateTime(clock()));
    }

    [RelayCommand]
    private async Task MiniPreviousAsync()
    {
        if (IsMiniMonthPickerOpen)
        {
            MiniCalendarYear = Math.Max(2000, MiniCalendarYear - 1);
            MiniCalendarHeaderText = MiniCalendarYear.ToString(CultureInfo.InvariantCulture);
            RebuildMiniCalendar(DateOnly.FromDateTime(clock()));
            return;
        }

        DateOnly prev = new DateOnly(MiniCalendarYear, MiniCalendarMonth, 1).AddMonths(-1);
        MiniCalendarYear = prev.Year;
        MiniCalendarMonth = prev.Month;
        await LoadAsync();
    }

    [RelayCommand]
    private async Task MiniNextAsync()
    {
        if (IsMiniMonthPickerOpen)
        {
            MiniCalendarYear = Math.Min(2100, MiniCalendarYear + 1);
            MiniCalendarHeaderText = MiniCalendarYear.ToString(CultureInfo.InvariantCulture);
            RebuildMiniCalendar(DateOnly.FromDateTime(clock()));
            return;
        }

        DateOnly next = new DateOnly(MiniCalendarYear, MiniCalendarMonth, 1).AddMonths(1);
        MiniCalendarYear = next.Year;
        MiniCalendarMonth = next.Month;
        await LoadAsync();
    }

    [RelayCommand]
    private async Task SelectMiniMonthAsync(MiniCalendarMonthOption? option)
    {
        if (option is null)
        {
            return;
        }

        DisplayYear = option.Year;
        DisplayMonth = option.Month;
        MiniCalendarYear = option.Year;
        MiniCalendarMonth = option.Month;
        IsMiniMonthPickerOpen = false;
        SelectedDate = new DateOnly(option.Year, option.Month, Math.Min(SelectedDate.Day, DateTime.DaysInMonth(option.Year, option.Month)));
        WeekStartDate = gridCalculator.GetMondayOfWeek(SelectedDate);
        await LoadAsync();
    }

    [RelayCommand]
    private async Task SelectDateAsync(DateOnly date)
    {
        bool monthChanged = date.Year != DisplayYear || date.Month != DisplayMonth;
        SelectedDate = date;
        DisplayYear = date.Year;
        DisplayMonth = date.Month;
        MiniCalendarYear = date.Year;
        MiniCalendarMonth = date.Month;
        WeekStartDate = gridCalculator.GetMondayOfWeek(date);

        if (monthChanged || DisplayMode != CalendarDisplayMode.Month)
        {
            await LoadAsync();
        }
        else
        {
            RebuildViewsFromCache();
        }
    }

    [RelayCommand]
    private void CloseEditor()
    {
        IsEditorOpen = false;
        BeginCreate();
    }

    public async Task MoveWeekAsync(int offset, CancellationToken cancellationToken = default)
    {
        WeekStartDate = WeekStartDate.AddDays(offset * 7);
        SelectedDate = WeekStartDate;
        DisplayYear = SelectedDate.Year;
        DisplayMonth = SelectedDate.Month;
        MiniCalendarYear = SelectedDate.Year;
        MiniCalendarMonth = SelectedDate.Month;
        await LoadAsync(cancellationToken);
    }

    public async Task GoToTodayAsync(CancellationToken cancellationToken = default)
    {
        DateOnly today = DateOnly.FromDateTime(clock());
        SelectedDate = today;
        DisplayYear = today.Year;
        DisplayMonth = today.Month;
        MiniCalendarYear = today.Year;
        MiniCalendarMonth = today.Month;
        IsMiniMonthPickerOpen = false;
        WeekStartDate = gridCalculator.GetMondayOfWeek(today);
        await LoadAsync(cancellationToken);
    }

    public void BeginEdit(CalendarOccurrence occurrence)
    {
        ArgumentNullException.ThrowIfNull(occurrence);
        EditingEventId = occurrence.EventId;
        IsEditing = true;
        IsEditorOpen = true;
    }

    public void BeginCreate(bool openEditor = false)
    {
        EditingEventId = null;
        IsEditing = false;
        if (openEditor)
        {
            IsEditorOpen = true;
        }
    }

    public async Task<Guid?> SaveAsync(
        CalendarEventDraft draft,
        CancellationToken cancellationToken = default)
    {
        if (EditingEventId is Guid eventId)
        {
            await calendarService.UpdateAsync(eventId, draft, cancellationToken);
            IsEditorOpen = false;
            await LoadAsync(cancellationToken);
            return eventId;
        }

        Guid createdId = await calendarService.CreateAsync(draft, cancellationToken);
        IsEditorOpen = false;
        await LoadAsync(cancellationToken);
        return createdId;
    }

    public async Task DeleteEditingAsync(CancellationToken cancellationToken = default)
    {
        if (EditingEventId is not Guid eventId)
        {
            return;
        }

        await calendarService.DeleteAsync(eventId, cancellationToken);
        BeginCreate();
        IsEditorOpen = false;
        await LoadAsync(cancellationToken);
    }

    private void SyncMonthAndWeekFromSelected()
    {
        DisplayYear = SelectedDate.Year;
        DisplayMonth = SelectedDate.Month;
        MiniCalendarYear = SelectedDate.Year;
        MiniCalendarMonth = SelectedDate.Month;
        WeekStartDate = gridCalculator.GetMondayOfWeek(SelectedDate);
    }

    private (DateOnly From, DateOnly Through) ResolveFetchRange() =>
        DisplayMode switch
        {
            CalendarDisplayMode.Day => (SelectedDate, SelectedDate),
            CalendarDisplayMode.WorkWeek => (WeekStartDate, WeekStartDate.AddDays(4)),
            CalendarDisplayMode.Week => (WeekStartDate, WeekStartDate.AddDays(6)),
            _ => ToTuple(gridCalculator.GetMonthGridBounds(DisplayYear, DisplayMonth))
        };

    private static (DateOnly From, DateOnly Through) ToTuple(CalendarMonthGridBounds bounds) =>
        (bounds.GridStart, bounds.GridEnd);

    private string BuildHeaderTitle() =>
        DisplayMode switch
        {
            CalendarDisplayMode.Day => SelectedDate.ToDateTime(TimeOnly.MinValue).ToString("d MMMM yyyy, dddd", SomniaFormatters.TurkishCulture),
            CalendarDisplayMode.WorkWeek => SomniaFormatters.FormatDateRange(WeekStartDate, WeekStartDate.AddDays(4)),
            CalendarDisplayMode.Week => SomniaFormatters.FormatDateRange(WeekStartDate, WeekStartDate.AddDays(6)),
            _ => gridCalculator.FormatMonthYearTitle(DisplayYear, DisplayMonth)
        };

    private void RebuildViewsFromCache(DateOnly? todayOverride = null)
    {
        DateOnly today = todayOverride ?? DateOnly.FromDateTime(clock());

        CalendarOccurrence[] filtered = loadedRangeOccurrences
            .Where(PassesEventTypeFilter)
            .ToArray();

        (DateOnly activeFrom, DateOnly activeThrough) = ResolveFetchRange();
        Occurrences = filtered
            .Where(o =>
            {
                DateOnly d = DateOnly.FromDateTime(o.StartAt);
                return d >= activeFrom && d <= activeThrough;
            })
            .ToArray();

        Dictionary<DateOnly, CalendarOccurrence[]> byDate = filtered
            .GroupBy(o => DateOnly.FromDateTime(o.StartAt))
            .ToDictionary(g => g.Key, g => g.OrderBy(o => o.StartAt).ToArray());

        // Aylık ızgara hücrelerini oluştur. // Build Outlook monthly grid cells.
        CalendarMonthGridBounds bounds = gridCalculator.GetMonthGridBounds(DisplayYear, DisplayMonth);
        MonthGridRowCount = bounds.TotalWeeks;
        int cellCount = bounds.TotalWeeks * 7;
        CalendarMonthCellItem[] cells = new CalendarMonthCellItem[cellCount];
        for (int i = 0; i < cellCount; i++)
        {
            DateOnly day = bounds.GridStart.AddDays(i);
            CalendarOccurrence[] dayEvents = byDate.TryGetValue(day, out var found) ? found : [];
            CalendarOccurrence[] visible = dayEvents.Take(MaxVisibleEventsPerMonthCell).ToArray();
            int overflow = Math.Max(0, dayEvents.Length - MaxVisibleEventsPerMonthCell);

            cells[i] = new CalendarMonthCellItem(
                day,
                gridCalculator.FormatGridCellDateLabel(day, DisplayMonth),
                IsCurrentMonth: day.Year == DisplayYear && day.Month == DisplayMonth,
                IsToday: day == today,
                IsSelected: day == SelectedDate,
                visible,
                overflow);
        }

        MonthCells = cells;

        // Gün / Çalışma Haftası / Hafta sütunlarını oluştur. // Build Day / WorkWeek / Week columns.
        int colCount = ColumnModeColumns;
        DateOnly colStart = DisplayMode == CalendarDisplayMode.Day ? SelectedDate : WeekStartDate;
        CalendarDayColumnItem[] columns = new CalendarDayColumnItem[colCount];
        for (int i = 0; i < colCount; i++)
        {
            DateOnly day = colStart.AddDays(i);
            CalendarOccurrence[] dayEvents = byDate.TryGetValue(day, out var found) ? found : [];
            string shortName = SomniaFormatters.TurkishCulture.DateTimeFormat.GetAbbreviatedDayName(day.DayOfWeek);
            string fullLabel = day.ToDateTime(TimeOnly.MinValue).ToString("d MMMM dddd", SomniaFormatters.TurkishCulture);
            columns[i] = new CalendarDayColumnItem(
                day,
                shortName,
                day.Day.ToString(CultureInfo.InvariantCulture),
                fullLabel,
                IsToday: day == today,
                IsSelected: day == SelectedDate,
                dayEvents);
        }

        DayColumns = columns;

        // Seçili gün yan panel ajandasını güncelle. // Update sidebar selected-day agenda.
        SelectedDayHeading = SelectedDate.ToDateTime(TimeOnly.MinValue)
            .ToString("d MMMM dddd", SomniaFormatters.TurkishCulture);
        SelectedDayEvents = byDate.TryGetValue(SelectedDate, out var selectedEvents) ? selectedEvents : [];

        RebuildMiniCalendar(today, byDate.Keys.ToHashSet());
    }

    private void RebuildMiniCalendar(DateOnly today, HashSet<DateOnly>? eventDates = null)
    {
        HashSet<DateOnly> indicators = eventDates ?? loadedRangeOccurrences
            .Where(PassesEventTypeFilter)
            .Select(o => DateOnly.FromDateTime(o.StartAt))
            .ToHashSet();

        MiniCalendarDays = gridCalculator.BuildMiniCalendarDays(
            MiniCalendarYear,
            MiniCalendarMonth,
            today,
            SelectedDate,
            indicators);

        MiniCalendarMonths = gridCalculator.BuildMonthPickerOptions(
            MiniCalendarYear,
            DisplayYear,
            DisplayMonth,
            today);
    }

    private bool PassesEventTypeFilter(CalendarOccurrence occurrence) =>
        occurrence.EventType switch
        {
            "Meeting" => ShowMeetings,
            "FocusBlock" => ShowFocusBlocks,
            "Routine" => ShowRoutines,
            _ => true
        };
}
