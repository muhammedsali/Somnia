using System.Windows;
using System.Windows.Controls;
using SomniaWPF.Somnia.ViewModels;

namespace SomniaWPF.Somnia.Views.Pages;

// Odak / Pomodoro sayfası arka plan kodu. // Code-behind for Focus / Pomodoro page.
public partial class FocusPage : Page
{
    public FocusPage()
    {
        InitializeComponent();
    }

    private void FocusPage_Unloaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is FocusViewModel viewModel)
        {
            viewModel.Dispose();
        }
    }
}
