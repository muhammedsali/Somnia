using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.ViewModels;
using MicaWPF.Controls;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Wpf.Ui.Controls;

namespace FluentFlyoutWPF.Somnia.Views;

public partial class SomniaWindow : MicaWindow
{
    private static SomniaWindow? instance;

    public SomniaWindow()
    {
        InitializeComponent();
        DataContext = new SomniaShellViewModel();

        RootNavigation.SelectionChanged += (_, _) =>
        {
            if (RootNavigation.SelectedItem is NavigationViewItem { Tag: SomniaPageKey page })
            {
                ((SomniaShellViewModel)DataContext).NavigateTo(page);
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

    private void SomniaWindow_Loaded(object sender, RoutedEventArgs e)
    {
        RootNavigation.Navigate(typeof(SomniaHomePage));
    }
}

public sealed class SomniaHomePage : Page
{
    public SomniaHomePage()
    {
        Content = new Grid
        {
            Margin = new Thickness(40),
            Children =
            {
                new System.Windows.Controls.TextBlock
                {
                    Text = "Somnia",
                    FontSize = 36,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = (Brush)Application.Current.FindResource("TextFillColorPrimaryBrush"),
                    VerticalAlignment = VerticalAlignment.Top
                }
            }
        };
    }
}
