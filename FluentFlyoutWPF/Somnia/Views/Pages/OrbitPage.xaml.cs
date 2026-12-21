using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace FluentFlyoutWPF.Somnia.Views.Pages;

public partial class OrbitPage : Page
{
    public OrbitPage()
    {
        InitializeComponent();
    }
}

public sealed class SomniaModuleNameConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not string moduleId || moduleId.Length == 0)
        {
            return string.Empty;
        }

        string resourceKey = $"SomniaModule{char.ToUpperInvariant(moduleId[0])}{moduleId[1..]}";
        return Application.Current.TryFindResource(resourceKey) as string ?? moduleId;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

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
        return Application.Current.TryFindResource(resourceKey) as string ?? moduleId;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}
