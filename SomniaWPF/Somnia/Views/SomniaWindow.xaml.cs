using System.Reflection;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using SomniaWPF.Classes;
using SomniaWPF.Classes.Settings;
using SomniaWPF.Somnia.Contracts;
using SomniaWPF.Somnia.Services;
using SomniaWPF.Somnia.Theming;
using SomniaWPF.Somnia.ViewModels;
using SomniaWPF.Somnia.Views.Pages;
using Wpf.Ui.Controls;

namespace SomniaWPF.Somnia.Views;

// Somnia ana masaüstü penceresi; dinamik modül menüsü ve sayfa yaşam döngüsünü yönetir.
// Main Somnia desktop window managing live module navigation visibility and page ViewModel lifecycle.
public partial class SomniaWindow : FluentWindow
{
    private static readonly DependencyProperty? UiTextAppearanceForegroundProperty =
        typeof(Wpf.Ui.Controls.TextBlock)
            .GetField("AppearanceForegroundProperty", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?
            .GetValue(null) as DependencyProperty;

    private static SomniaWindow? instance;
    private SomniaRuntime? runtime;
    private SomniaPageKey? pendingNavigationPage;
    private Type? pendingPageType;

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
                        new SomniaMediaBridge(),
                        clock: null,
                        prayerTimesService: runtime.PrayerTimesService,
                        prayerTrackingService: runtime.PrayerTrackingService);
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
                    NotesViewModel notesViewModel = new(
                        runtime.NotesService,
                        runtime.GoogleKeepImportService,
                        runtime.GoogleSyncCoordinator);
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
                case PrayerTimesPage prayerTimesPage:
                    PrayerTimesViewModel prayerTimesViewModel = new(
                        runtime.PrayerTimesService,
                        enableTimer: true,
                        prayerTrackingService: runtime.PrayerTrackingService);
                    prayerTimesPage.DataContext = prayerTimesViewModel;
                    await prayerTimesViewModel.LoadAsync();
                    break;
                case LocalDataPage localDataPage:
                    LocalDataViewModel localDataVm =
                        ((SomniaShellViewModel)DataContext).LocalDataViewModel
                        ?? throw new InvalidOperationException("The Somnia runtime has not been attached.");
                    localDataPage.DataContext = localDataVm;
                    await localDataVm.LoadGoogleStatusAsync();
                    break;
            }

            // Geri tuşunu yalnızca başlık çubuğunda göster (Ana Sayfa'da gizle); sol menü asla kaymaz.
            // Show back button only in the title bar on non-Home pages so the left pane never shifts.
            bool isHomePage = args.Page is OrbitPage;
            RootNavigation.IsBackButtonVisible = NavigationViewBackButtonVisible.Collapsed;
            TitleBarBackButton.Visibility = isHomePage ? Visibility.Collapsed : Visibility.Visible;

            // Sayfa geçişlerinde aktif temanın metin kontrastını ve panel genişliğini koru.
            // Keep active theme text contrast and pane width consistent across page navigations.
            await Dispatcher.InvokeAsync(() =>
            {
                SyncNavigationPaneColumnWidth(RootNavigation);
                ApplyDirectThemedTextBrushes(this, ThemeManager.CurrentMode);
            }, DispatcherPriority.Loaded);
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

    // Pencereyi açar/öne getirir ve doğrudan belirtilen Somnia sayfasına yönlendirir (ör. Görev Çubuğu ezan vakti tıklaması).
    // Opens/focuses the window and navigates directly to the requested Somnia page (e.g. clicking taskbar prayer badge).
    public static void ShowAndNavigate(SomniaPageKey pageKey)
    {
        Dispatcher dispatcher = Application.Current.Dispatcher;
        if (!dispatcher.CheckAccess())
        {
            dispatcher.Invoke(() => ShowAndNavigate(pageKey));
            return;
        }

        if (instance is null)
        {
            instance = new SomniaWindow { pendingNavigationPage = pageKey };
            instance.Closed += (_, _) => instance = null;
            instance.Show();
        }
        else if (instance.runtime is not null)
        {
            instance.NavigateToPage(pageKey);
        }
        else
        {
            instance.pendingNavigationPage = pageKey;
            instance.pendingPageType = null;
        }

        if (instance.WindowState == WindowState.Minimized)
        {
            instance.WindowState = WindowState.Normal;
        }

        instance.Activate();
        instance.Focus();
    }

    // Pencereyi açar/öne getirir ve doğrudan belirtilen WPF sayfa türüne (ör. SystemPage, AdvancedPage) geçer.
    // Opens/focuses the single SomniaWindow and navigates directly to a concrete page type (e.g., SystemPage).
    public static void ShowAndNavigateToPage(Type pageType)
    {
        ArgumentNullException.ThrowIfNull(pageType);

        Dispatcher dispatcher = Application.Current.Dispatcher;
        if (!dispatcher.CheckAccess())
        {
            dispatcher.Invoke(() => ShowAndNavigateToPage(pageType));
            return;
        }

        if (instance is null)
        {
            instance = new SomniaWindow { pendingPageType = pageType };
            instance.Closed += (_, _) => instance = null;
            instance.Show();
        }
        else if (instance.runtime is not null)
        {
            instance.RootNavigation.Navigate(pageType);
        }
        else
        {
            instance.pendingPageType = pageType;
            instance.pendingNavigationPage = null;
        }

        if (instance.WindowState == WindowState.Minimized)
        {
            instance.WindowState = WindowState.Normal;
        }

        instance.Activate();
        instance.Focus();
    }

    // Alt ayar sayfalarına (ör. Gelişmiş Ayarlar) aktif Somnia penceresinden doğrudan geçiş yapar.
    // Navigates directly to settings sub-pages (e.g., Advanced Settings) inside the active Somnia window.
    public static bool TryNavigateToSubPage(Type pageType)
    {
        if (instance is null)
        {
            return false;
        }

        instance.RootNavigation.Navigate(pageType);
        return true;
    }

    private void TitleBarBackButton_Click(object sender, RoutedEventArgs e)
    {
        if (!RootNavigation.GoBack())
        {
            NavigateToPage(SomniaPageKey.Orbit);
        }
    }

    private void QuickThemeToggleButton_Click(object sender, RoutedEventArgs e)
    {
        SomniaThemeMode nextMode = SomniaThemeModeHelper.GetNext(ThemeManager.CurrentMode);
        SettingsManager.Current.AppTheme = (int)nextMode;
    }

    private void UpdateQuickThemeButton(SomniaThemeMode mode)
    {
        if (!Dispatcher.CheckAccess())
        {
            _ = Dispatcher.InvokeAsync(() => UpdateQuickThemeButton(mode));
            return;
        }

        switch (mode)
        {
            case SomniaThemeMode.Light:
                QuickThemeIcon.Symbol = SymbolRegular.WeatherSunny24;
                QuickThemeLabel.SetResourceReference(System.Windows.Controls.TextBlock.TextProperty, "AppThemeLight");
                break;
            case SomniaThemeMode.Dark:
                QuickThemeIcon.Symbol = SymbolRegular.WeatherMoon24;
                QuickThemeLabel.SetResourceReference(System.Windows.Controls.TextBlock.TextProperty, "AppThemeDark");
                break;
            default:
                QuickThemeIcon.Symbol = SymbolRegular.Sparkle24;
                QuickThemeLabel.SetResourceReference(System.Windows.Controls.TextBlock.TextProperty, "AppThemeRgbWave");
                break;
        }

        // WPF-UI NavigationView tema geçişi sonrasında sol panel sütununu 240px'e sabitle ve tüm metin fırçalarını yenile.
        // Lock NavigationView pane column to 240px and refresh themed TextBlock foregrounds after theme switches.
        _ = RefreshLayoutAndTextBrushesAfterThemeChangeAsync(mode);
    }

    private void RootNavigation_PaneStateChanged(NavigationView sender, RoutedEventArgs args)
    {
        SyncNavigationPaneColumnWidth(sender);
    }

    private async Task RefreshLayoutAndTextBrushesAfterThemeChangeAsync(SomniaThemeMode mode)
    {
        await Task.Delay(120);
        if (!IsLoaded)
        {
            return;
        }

        await Dispatcher.InvokeAsync(() =>
        {
            SyncNavigationPaneColumnWidth(RootNavigation);
            ApplyDirectThemedTextBrushes(this, mode);
            RootNavigation.InvalidateMeasure();
            RootNavigation.UpdateLayout();
        }, DispatcherPriority.Render);
    }

    // Sol menü açıkken 240px sabitler, küçültüldüğünde kompakt ikon genişliğine (Auto) uyarlar.
    // Locks the left pane column to 240px when expanded and restores compact Auto width when collapsed.
    private static void SyncNavigationPaneColumnWidth(NavigationView navigationView)
    {
        const double expandedPaneWidth = 240.0;
        navigationView.OpenPaneLength = expandedPaneWidth;

        if (VisualTreeHelper.GetChildrenCount(navigationView) > 0 &&
            VisualTreeHelper.GetChild(navigationView, 0) is System.Windows.Controls.Grid rootGrid &&
            rootGrid.ColumnDefinitions.Count >= 2)
        {
            if (navigationView.IsPaneOpen)
            {
                rootGrid.ColumnDefinitions[0].Width = new GridLength(expandedPaneWidth, GridUnitType.Pixel);
                rootGrid.ColumnDefinitions[0].MaxWidth = expandedPaneWidth;
            }
            else
            {
                rootGrid.ColumnDefinitions[0].Width = GridLength.Auto;
                rootGrid.ColumnDefinitions[0].MaxWidth = double.PositiveInfinity;
            }

            rootGrid.ColumnDefinitions[1].Width = new GridLength(1.0, GridUnitType.Star);
        }
    }

    // Tema değişiminde WPF-UI TextBlock kontrollerinin Foreground değerini aktif temaya doğrudan uygular.
    // Directly assigns WPF-UI TextBlock Foreground brushes so Light/Dark/RGB switches stay sharp immediately.
    private static void ApplyDirectThemedTextBrushes(DependencyObject root, SomniaThemeMode mode)
    {
        bool isLight = SomniaThemeModeHelper.IsLightTheme(mode);
        Brush primaryBrush = CreateFrozenBrush(isLight ? Color.FromRgb(0x0F, 0x17, 0x2A) : Colors.White);
        Brush secondaryBrush = CreateFrozenBrush(isLight ? Color.FromRgb(0x47, 0x55, 0x69) : Color.FromArgb(0xCC, 0xFF, 0xFF, 0xFF));
        Brush tertiaryBrush = CreateFrozenBrush(isLight ? Color.FromRgb(0x64, 0x74, 0x8B) : Color.FromArgb(0x9C, 0xFF, 0xFF, 0xFF));

        HashSet<DependencyObject> visited = [];
        ApplyDirectThemedTextBrushesRecursive(root, primaryBrush, secondaryBrush, tertiaryBrush, visited);
    }

    private static SolidColorBrush CreateFrozenBrush(Color color)
    {
        SolidColorBrush brush = new(color);
        brush.Freeze();
        return brush;
    }

    private static void ApplyDirectThemedTextBrushesRecursive(
        DependencyObject root,
        Brush primaryBrush,
        Brush secondaryBrush,
        Brush tertiaryBrush,
        HashSet<DependencyObject> visited)
    {
        if (!visited.Add(root))
        {
            return;
        }

        if (root is Wpf.Ui.Controls.TextBlock uiText)
        {
            Brush? target = uiText.Appearance switch
            {
                Wpf.Ui.Controls.TextColor.Secondary => secondaryBrush,
                Wpf.Ui.Controls.TextColor.Tertiary => tertiaryBrush,
                Wpf.Ui.Controls.TextColor.Primary => primaryBrush,
                _ => null
            };

            if (target is not null)
            {
                if (UiTextAppearanceForegroundProperty is not null)
                {
                    uiText.SetValue(UiTextAppearanceForegroundProperty, target);
                }

                uiText.Foreground = target;
            }
        }

        int visualCount = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < visualCount; i++)
        {
            ApplyDirectThemedTextBrushesRecursive(
                VisualTreeHelper.GetChild(root, i),
                primaryBrush,
                secondaryBrush,
                tertiaryBrush,
                visited);
        }

        if (root is System.Windows.Controls.ContentControl { Content: DependencyObject contentObj })
        {
            ApplyDirectThemedTextBrushesRecursive(contentObj, primaryBrush, secondaryBrush, tertiaryBrush, visited);
        }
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

            if (current is NavigationViewItem { TargetPageType: Type footerPageType })
            {
                RootNavigation.Navigate(footerPageType);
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
        ThemeManager.ThemeChanged += UpdateQuickThemeButton;
        UpdateQuickThemeButton(ThemeManager.CurrentMode);
        ((SomniaShellViewModel)DataContext).AttachRuntime(runtime);
        await SyncNavigationMenuVisibilityAsync();
        if (pendingPageType is { } requestedType)
        {
            pendingPageType = null;
            pendingNavigationPage = null;
            RootNavigation.Navigate(requestedType);
        }
        else if (pendingNavigationPage is { } requestedPage)
        {
            pendingNavigationPage = null;
            RootNavigation.Navigate(GetPageType(requestedPage));
        }
        else
        {
            RootNavigation.Navigate(typeof(OrbitPage));
        }
    }

    private void SomniaWindow_Closed(object? sender, EventArgs e)
    {
        ThemeManager.ThemeChanged -= UpdateQuickThemeButton;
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
        NavPrayerItem.Visibility = installed.Contains("prayer") ? Visibility.Visible : Visibility.Collapsed;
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
            SomniaPageKey.PrayerTimes => typeof(PrayerTimesPage),
            SomniaPageKey.LocalData => typeof(LocalDataPage),
            _ => throw new ArgumentOutOfRangeException(nameof(pageKey), pageKey, null)
        };
}
