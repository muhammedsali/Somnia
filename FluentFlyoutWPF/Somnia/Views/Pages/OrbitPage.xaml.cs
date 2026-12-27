using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Data;
using FluentFlyoutWPF.Somnia.ViewModels;
using FluentFlyoutWPF.Somnia.Views.Dialogs;

namespace FluentFlyoutWPF.Somnia.Views.Pages;

// Ana Sayfa (Jarvis Komuta Merkezi) arka plan kodu; hızlı diyalog açma ve kart navigasyonunu yönetir.
// Code-behind for Home (Jarvis Command Center); coordinates quick dialogs and card navigation.
public partial class OrbitPage : Page
{
    public OrbitPage()
    {
        InitializeComponent();
    }

    private OrbitViewModel? ViewModel => DataContext as OrbitViewModel;

    private async void QuickNote_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel is null)
        {
            return;
        }

        IReadOnlyList<NoteFolderSummary> folders = await ViewModel.GetNoteFoldersAsync();
        NoteEditorDialog dialog = new(folders, note: null, isChecklist: false)
        {
            Owner = Window.GetWindow(this)
        };
        if (dialog.ShowDialog() == true)
        {
            await ViewModel.SaveQuickNoteAsync(dialog.Draft);
        }
    }

    private async void QuickTask_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel is null)
        {
            return;
        }

        QuickTaskDialog dialog = new()
        {
            Owner = Window.GetWindow(this)
        };
        if (dialog.ShowDialog() == true)
        {
            await ViewModel.SaveQuickTaskAsync(dialog.Draft);
        }
    }

    private void MediaCover_MouseLeftButtonUp(object sender, MouseButtonEventArgs e) =>
        ViewModel?.MediaOpenPlayerCommand.Execute(null);

    private void NotesCard_Click(object sender, MouseButtonEventArgs e) =>
        ViewModel?.OpenPageCommand.Execute(SomniaPageKey.Notes);

    private void FinanceCard_Click(object sender, MouseButtonEventArgs e) =>
        ViewModel?.OpenPageCommand.Execute(SomniaPageKey.Finance);

    private void WaterCard_Click(object sender, MouseButtonEventArgs e) =>
        ViewModel?.OpenPageCommand.Execute(SomniaPageKey.Water);

    private void TasksCard_Click(object sender, MouseButtonEventArgs e) =>
        ViewModel?.OpenPageCommand.Execute(SomniaPageKey.Tasks);

    private void CalendarCard_Click(object sender, MouseButtonEventArgs e) =>
        ViewModel?.OpenPageCommand.Execute(SomniaPageKey.Calendar);

    private void CatalogCard_Click(object sender, MouseButtonEventArgs e) =>
        ViewModel?.OpenPageCommand.Execute(SomniaPageKey.ModuleCatalog);

    private void OrbitPage_Unloaded(object sender, RoutedEventArgs e) =>
        ViewModel?.Dispose();
}

// Modül kimliğinden yerelleştirilmiş modül adını döndürür. // Resolves localized module name from module identifier.
public sealed class SomniaModuleNameConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not string moduleId || moduleId.Length == 0)
        {
            return string.Empty;
        }

        if (moduleId.Equals("quicklinks", StringComparison.OrdinalIgnoreCase))
        {
            return Application.Current?.TryFindResource("SomniaModuleQuickLinks") as string ?? "Hızlı Komutlar";
        }

        string resourceKey = $"SomniaModule{char.ToUpperInvariant(moduleId[0])}{moduleId[1..]}";
        return Application.Current?.TryFindResource(resourceKey) as string
            ?? SomniaModuleCatalog.Find(moduleId)?.DefaultName
            ?? moduleId;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

// Modül erişilebilirlik navigasyon metnini döndürür. // Resolves accessible navigation name for a module card.
public sealed class SomniaModuleNavigationNameConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not string moduleId || moduleId.Length == 0)
        {
            return string.Empty;
        }

        string moduleName = $"{char.ToUpperInvariant(moduleId[0])}{moduleId[1..]}";
        string resourceKey = $"SomniaOrbit{moduleName}Navigation";
        return Application.Current?.TryFindResource(resourceKey) as string
            ?? SomniaModuleCatalog.Find(moduleId)?.DefaultName
            ?? moduleId;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}
