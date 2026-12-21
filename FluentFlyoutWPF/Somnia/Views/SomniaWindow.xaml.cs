using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia;
using FluentFlyoutWPF.Somnia.ViewModels;
using FluentFlyoutWPF.Somnia.Views.Pages;
using MicaWPF.Controls;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Wpf.Ui.Controls;

namespace FluentFlyoutWPF.Somnia.Views;

public partial class SomniaWindow : MicaWindow
{
    private static SomniaWindow? instance;
    private SomniaRuntime? runtime;

    public SomniaWindow()
    {
        InitializeComponent();
        DataContext = new SomniaShellViewModel();

        RootNavigation.SelectionChanged += (_, _) =>
        {
            if (RootNavigation.SelectedItem is NavigationViewItem { Tag: SomniaPageKey page })
            {
                ((SomniaShellViewModel)DataContext).NavigateTo(page);
                if (runtime is null)
                {
                    return;
                }

                switch (page)
                {
                    case SomniaPageKey.Orbit:
                        RootNavigation.Navigate(typeof(OrbitPage));
                        break;
                    case SomniaPageKey.ModuleCatalog:
                        RootNavigation.Navigate(typeof(ModuleCatalogPage));
                        break;
                    case SomniaPageKey.Notes:
                        RootNavigation.Navigate(typeof(NotesPage));
                        break;
                    case SomniaPageKey.Tasks:
                        RootNavigation.Navigate(typeof(TasksPage));
                        break;
                    case SomniaPageKey.Calendar:
                        RootNavigation.Navigate(typeof(CalendarPage));
                        break;
                    case SomniaPageKey.Finance:
                        RootNavigation.Navigate(typeof(FinancePage));
                        break;
                    case SomniaPageKey.Water:
                        RootNavigation.Navigate(typeof(WaterPage));
                        break;
                    case SomniaPageKey.LocalData:
                        RootNavigation.Navigate(typeof(LocalDataPage));
                        break;
                }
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
                        runtime.CalendarService);
                    orbitViewModel.NavigationRequested += pageKey =>
                    {
                        ((SomniaShellViewModel)DataContext).NavigateTo(pageKey);
                        RootNavigation.Navigate(GetPageType(pageKey));
                    };
                    orbitPage.DataContext = orbitViewModel;
                    await orbitViewModel.RefreshAsync();
                    break;
                case ModuleCatalogPage catalogPage:
                    ModuleCatalogViewModel catalogViewModel = new(runtime.OrbitService);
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
                case LocalDataPage localDataPage:
                    localDataPage.DataContext =
                        ((SomniaShellViewModel)DataContext).LocalDataViewModel
                        ?? throw new InvalidOperationException("The Somnia runtime has not been attached.");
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

        ((SomniaShellViewModel)DataContext).AttachRuntime(runtime);
        RootNavigation.Navigate(typeof(OrbitPage));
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
            SomniaPageKey.LocalData => typeof(LocalDataPage),
            _ => throw new ArgumentOutOfRangeException(nameof(pageKey), pageKey, null)
        };
}
