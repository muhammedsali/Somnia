using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Services;
using FluentFlyoutWPF.Somnia.ViewModels;
using FluentFlyoutWPF.Somnia.Views.Pages;
using Wpf.Ui.Controls;

namespace FluentFlyoutWPF.Somnia.Views;

// Somnia ana masaüstü penceresi; dinamik modül menüsü ve sayfa yaşam döngüsünü yönetir.
// Main Somnia desktop window managing live module navigation visibility and page ViewModel lifecycle.
public partial class SomniaWindow : FluentWindow
{
    private static SomniaWindow? instance;
    private SomniaRuntime? runtime;

    public SomniaWindow()
    {
        // Tüm WPF kontrollerinin (DatePicker, sayısal biçimlendirme vb.) Türkçe (tr-TR) çalışmasını sağlar.
        // Ensures all WPF controls (DatePicker, formatting, etc.) use Turkish (tr-TR) culture.
        Language = XmlLanguage.GetLanguage("tr-TR");
        InitializeComponent();
        DataContext = new SomniaShellViewModel();

        RootNavigation.SelectionChanged += (_, _) =>
        {
            if (RootNavigation.SelectedItem is NavigationViewItem { Tag: SomniaPageKey page })
            {
                ((SomniaShellViewModel)DataContext).NavigateTo(page);
            }
        };

        RootNavigation.Navigated += async (_, args) =>
        {
            if (runtime is null)
            {
                return;
            }

            switch (args.Page)
            {
                case OrbitPage orbitPage:
                    OrbitViewModel orbitViewModel = new(
                        runtime.OrbitService,
                        runtime.NotesService,
                        runtime.FinanceService,
                        runtime.WaterService,
                        runtime.TasksService,
                        runtime.CalendarService,
                        runtime.FocusService,
                        runtime.HabitsService,
                        runtime.QuickLinksService,
                        runtime.GoogleAuthService,
                        runtime.GoogleSyncCoordinator,
                        new FluentFlyoutMediaBridge());
                    orbitViewModel.NavigationRequested += NavigateToPage;
                    orbitPage.DataContext = orbitViewModel;
                    await orbitViewModel.RefreshAsync();
                    break;
                case ModuleCatalogPage catalogPage:
                    ModuleCatalogViewModel catalogViewModel = new(runtime.OrbitService);
                    catalogViewModel.NavigationRequested += NavigateToPage;
                    catalogPage.DataContext = catalogViewModel;
                    await catalogViewModel.LoadAsync();
                    break;
                case NotesPage notesPage:
                    NotesViewModel notesViewModel = new(runtime.NotesService);
                    notesPage.DataContext = notesViewModel;
                    await notesViewModel.LoadAsync();
                    break;
                case TasksPage tasksPage:
                    TasksViewModel tasksViewModel = new(runtime.TasksService);
                    tasksPage.DataContext = tasksViewModel;
                    await tasksViewModel.LoadAsync();
                    break;
                case CalendarPage calendarPage:
                    CalendarViewModel calendarViewModel = new(runtime.CalendarService);
                    calendarPage.DataContext = calendarViewModel;
                    await calendarViewModel.LoadAsync();
                    break;
                case FinancePage financePage:
                    FinanceViewModel financeViewModel = new(runtime.FinanceService);
                    financePage.DataContext = financeViewModel;
                    await financeViewModel.LoadAsync();
                    break;
                case WaterPage waterPage:
                    WaterViewModel waterViewModel = new(runtime.WaterService);
                    waterPage.DataContext = waterViewModel;
                    await waterViewModel.LoadAsync();
                    break;
                case FocusPage focusPage:
                    FocusViewModel focusViewModel = new(runtime.FocusService);
                    focusPage.DataContext = focusViewModel;
                    await focusViewModel.LoadAsync();
                    break;
                case HabitsPage habitsPage:
                    HabitsViewModel habitsViewModel = new(runtime.HabitsService);
                    habitsPage.DataContext = habitsViewModel;
                    await habitsViewModel.LoadAsync();
                    break;
                case QuickLinksPage quickLinksPage:
                    QuickLinksViewModel quickLinksViewModel = new(runtime.QuickLinksService);
                    quickLinksPage.DataContext = quickLinksViewModel;
                    await quickLinksViewModel.LoadAsync();
                    break;
                case LocalDataPage localDataPage:
                    LocalDataViewModel localDataVm =
                        ((SomniaShellViewModel)DataContext).LocalDataViewModel
                        ?? throw new InvalidOperationException("The Somnia runtime has not been attached.");
                    localDataPage.DataContext = localDataVm;
                    await localDataVm.LoadGoogleStatusAsync();
                    break;
            }
        };
    }

    public static void ShowInstance()
    {
        Dispatcher dispatcher = Application.Current.Dispatcher;
        if (!dispatcher.CheckAccess())
        {
            dispatcher.Invoke(ShowInstance);
            return;
        }

        if (instance is null)
        {
            instance = new SomniaWindow();
            instance.Closed += (_, _) => instance = null;
            instance.Show();
        }

        if (instance.WindowState == WindowState.Minimized)
        {
            instance.WindowState = WindowState.Normal;
        }

        instance.Activate();
        instance.Focus();
    }

    private void NavigateToPage(SomniaPageKey pageKey)
    {
        ((SomniaShellViewModel)DataContext).NavigateTo(pageKey);
        RootNavigation.Navigate(GetPageType(pageKey));
    }

    private void SomniaNavigationView_PreviewMouseLeftButtonUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        DependencyObject? current = e.OriginalSource as DependencyObject;
        while (current is not null && current != sender)
        {
            if (current is NavigationViewItem { Tag: SomniaPageKey page })
            {
                ((SomniaShellViewModel)DataContext).NavigateTo(page);
                if (runtime is not null)
                {
                    RootNavigation.Navigate(GetPageType(page));
                }
                break;
            }

            current = VisualTreeHelper.GetParent(current);
        }
    }

    private async void SomniaWindow_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            runtime = await SomniaRuntime.CreateAsync();
        }
        catch (Exception)
        {
            System.Windows.MessageBox.Show(
                this,
                (string)Application.Current.FindResource("SomniaDatabaseInitializationFailed"),
                "Somnia",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error);
            Close();
            return;
        }

        runtime.OrbitService.ModulesChanged += OnInstalledModulesChanged;
        ((SomniaShellViewModel)DataContext).AttachRuntime(runtime);
        await SyncNavigationMenuVisibilityAsync();
        RootNavigation.Navigate(typeof(OrbitPage));
    }

    private void SomniaWindow_Closed(object? sender, EventArgs e)
    {
        if (runtime is not null)
        {
            runtime.OrbitService.ModulesChanged -= OnInstalledModulesChanged;
        }
    }

    private void OnInstalledModulesChanged()
    {
        _ = Dispatcher.InvokeAsync(async () => await SyncNavigationMenuVisibilityAsync());
    }

    // Yüklü modüllere göre sol navigasyon menüsünü anlık günceller.
    // Updates left navigation pane item visibility in real time based on installed SQLite modules.
    private async Task SyncNavigationMenuVisibilityAsync()
    {
        if (runtime is null)
        {
            return;
        }

        OrbitOverview overview = await runtime.OrbitService.GetOrbitAsync();
        HashSet<string> installed = overview.InstalledModules
            .Select(module => module.Id)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        NavNotesItem.Visibility = installed.Contains("notes") ? Visibility.Visible : Visibility.Collapsed;
        NavTasksItem.Visibility = installed.Contains("tasks") ? Visibility.Visible : Visibility.Collapsed;
        NavCalendarItem.Visibility = installed.Contains("calendar") ? Visibility.Visible : Visibility.Collapsed;
        NavFinanceItem.Visibility = installed.Contains("finance") ? Visibility.Visible : Visibility.Collapsed;
        NavWaterItem.Visibility = installed.Contains("water") ? Visibility.Visible : Visibility.Collapsed;
        NavFocusItem.Visibility = installed.Contains("focus") ? Visibility.Visible : Visibility.Collapsed;
        NavHabitsItem.Visibility = installed.Contains("habits") ? Visibility.Visible : Visibility.Collapsed;
        NavQuickLinksItem.Visibility = installed.Contains("quicklinks") ? Visibility.Visible : Visibility.Collapsed;
    }

    private static Type GetPageType(SomniaPageKey pageKey) =>
        pageKey switch
        {
            SomniaPageKey.Orbit => typeof(OrbitPage),
            SomniaPageKey.ModuleCatalog => typeof(ModuleCatalogPage),
            SomniaPageKey.Notes => typeof(NotesPage),
            SomniaPageKey.Tasks => typeof(TasksPage),
            SomniaPageKey.Calendar => typeof(CalendarPage),
            SomniaPageKey.Finance => typeof(FinancePage),
            SomniaPageKey.Water => typeof(WaterPage),
            SomniaPageKey.Focus => typeof(FocusPage),
            SomniaPageKey.Habits => typeof(HabitsPage),
            SomniaPageKey.QuickLinks => typeof(QuickLinksPage),
            SomniaPageKey.LocalData => typeof(LocalDataPage),
            _ => throw new ArgumentOutOfRangeException(nameof(pageKey), pageKey, null)
        };
}
