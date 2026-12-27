using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Services;
using FluentFlyoutWPF.Somnia.ViewModels;

namespace FluentFlyoutWPF.Somnia.Views.Pages;

// Su Takibi sayfası arka plan kodu; hızlı ekleme, hedef kaydetme ve kayıt silme işlemlerini yönetir.
// Code-behind for Water Tracking page handling quick add, daily target, and entry deletion.
public partial class WaterPage : Page
{
    public WaterPage()
    {
        InitializeComponent();
    }

    private WaterViewModel ViewModel => (WaterViewModel)DataContext;

    private async void AddIntake_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (sender is not FrameworkElement { Tag: string amountText } ||
                !int.TryParse(amountText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int amountMl))
            {
                throw new InvalidOperationException("Geçerli bir su miktarı seçin.");
            }

            string label = amountMl switch
            {
                200 => "Küçük Bardak",
                250 => FindResource("SomniaWaterLabelGlass").ToString()!,
                _ => FindResource("SomniaWaterLabelBottle").ToString()!
            };
            await ViewModel.AddIntakeAsync(amountMl, label);
        }
        catch (Exception exception)
        {
            ShowOperationError(exception);
        }
    }

    private async void DeleteIntake_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: WaterIntakeOverview intake })
        {
            return;
        }

        try
        {
            await ViewModel.DeleteIntakeAsync(intake.Id);
        }
        catch (Exception exception)
        {
            ShowOperationError(exception);
        }
    }

    private async void SaveTarget_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!int.TryParse(
                    ViewModel.TargetText,
                    NumberStyles.Integer,
                    SomniaFormatters.TurkishCulture,
                    out int targetMl) ||
                targetMl <= 0)
            {
                throw new FormatException("Pozitif bir günlük su hedefi (ml) girin.");
            }

            await ViewModel.SetDailyGoalAsync(targetMl);
        }
        catch (Exception exception)
        {
            ShowOperationError(exception);
        }
    }

    private void ShowOperationError(Exception exception)
    {
        MessageBox.Show(
            Window.GetWindow(this),
            $"{FindResource("SomniaWorkspaceOperationFailed")}{Environment.NewLine}{exception.Message}",
            FindResource("SomniaWaterTitle").ToString(),
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }
}
