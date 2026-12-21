using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Services;

namespace FluentFlyoutWPF.Somnia.ViewModels;

public partial class OrbitViewModel(
    OrbitService orbitService,
    NotesService notesService,
    FinanceService financeService,
    WaterService waterService,
    TasksService tasksService,
    CalendarService calendarService) : ObservableObject
{
    private const int UpcomingCalendarDays = 6;

    [ObservableProperty]
    private OrbitOverview? orbit;

    [ObservableProperty]
    private bool orbitAvailable;

    [ObservableProperty]
    private int? notesCount;

    [ObservableProperty]
    private bool notesAvailable;

    [ObservableProperty]
    private decimal? financeIncome;

    [ObservableProperty]
    private decimal? financeExpense;

    [ObservableProperty]
    private decimal? financeBalance;

    [ObservableProperty]
    private bool financeAvailable;

    [ObservableProperty]
    private int? waterIntakeMl;

    [ObservableProperty]
    private int? waterTargetMl;

    [ObservableProperty]
    private bool waterAvailable;

    [ObservableProperty]
    private int? pendingTaskCount;

    [ObservableProperty]
    private bool tasksAvailable;

    [ObservableProperty]
    private int? upcomingEventCount;

    [ObservableProperty]
    private DateOnly? upcomingRangeStart;

    [ObservableProperty]
    private DateOnly? upcomingRangeEnd;

    [ObservableProperty]
    private bool calendarAvailable;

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

        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        DateOnly rangeEnd = today.AddDays(UpcomingCalendarDays);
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
                    NotesAvailable = true;
                },
                () => NotesCount = null,
                cancellationToken);
            await LoadSummaryAsync(
                () => financeService.GetOverviewAsync(today.Year, today.Month, cancellationToken),
                result =>
                {
                    FinanceIncome = result.Income;
                    FinanceExpense = result.Expense;
                    FinanceBalance = result.Balance;
                    FinanceAvailable = true;
                },
                () =>
                {
                    FinanceIncome = null;
                    FinanceExpense = null;
                    FinanceBalance = null;
                },
                cancellationToken);
            await LoadSummaryAsync(
                () => waterService.GetOverviewAsync(today, cancellationToken),
                result =>
                {
                    WaterIntakeMl = result.TotalMl;
                    WaterTargetMl = result.TargetMl;
                    WaterAvailable = true;
                },
                () =>
                {
                    WaterIntakeMl = null;
                    WaterTargetMl = null;
                },
                cancellationToken);
            await LoadSummaryAsync(
                () => tasksService.GetTasksAsync(TaskFilter.Pending, cancellationToken),
                result =>
                {
                    PendingTaskCount = result.Count;
                    TasksAvailable = true;
                },
                () => PendingTaskCount = null,
                cancellationToken);
            await LoadSummaryAsync(
                () => calendarService.GetOccurrencesAsync(today, rangeEnd, cancellationToken),
                result =>
                {
                    UpcomingEventCount = result.Count;
                    UpcomingRangeStart = today;
                    UpcomingRangeEnd = rangeEnd;
                    CalendarAvailable = true;
                },
                () =>
                {
                    UpcomingEventCount = null;
                    UpcomingRangeStart = null;
                    UpcomingRangeEnd = null;
                },
                cancellationToken);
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
        if (TryGetPageKey(moduleId, out SomniaPageKey pageKey))
        {
            NavigationRequested?.Invoke(pageKey);
        }
    }

    private static bool CanOpenModule(string moduleId) =>
        TryGetPageKey(moduleId, out _);

    private static bool TryGetPageKey(string moduleId, out SomniaPageKey pageKey)
    {
        pageKey = moduleId switch
        {
            "notes" => SomniaPageKey.Notes,
            "finance" => SomniaPageKey.Finance,
            "water" => SomniaPageKey.Water,
            "tasks" => SomniaPageKey.Tasks,
            "calendar" => SomniaPageKey.Calendar,
            _ => default
        };
        return moduleId is "notes" or "finance" or "water" or "tasks" or "calendar";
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
