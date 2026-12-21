using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using FluentFlyoutWPF.Somnia.ViewModels;

namespace FluentFlyoutWPF.Somnia.Views.Pages;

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
                throw new InvalidOperationException("Select a valid water amount.");
            }

            string labelKey = amountMl == 250 ? "SomniaWaterLabelGlass" : "SomniaWaterLabelBottle";
            await ViewModel.AddIntakeAsync(amountMl, FindResource(labelKey).ToString()!);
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
                    CultureInfo.CurrentCulture,
                    out int targetMl) ||
                targetMl <= 0)
            {
                throw new FormatException("Enter a positive daily water target.");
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
        string details = exception is ArgumentException or FormatException or InvalidOperationException
            ? FindResource("SomniaWorkspaceInvalidInput").ToString()!
            : exception.Message;
        MessageBox.Show(
            Window.GetWindow(this),
            $"{FindResource("SomniaWorkspaceOperationFailed")}{Environment.NewLine}{details}",
            FindResource("SomniaWaterTitle").ToString(),
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }
}
