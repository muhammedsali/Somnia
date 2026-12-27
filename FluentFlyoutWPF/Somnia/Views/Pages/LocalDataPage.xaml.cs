using System.Windows;
using System.Windows.Controls;
using FluentFlyoutWPF.Somnia.ViewModels;
using Microsoft.Win32;

namespace FluentFlyoutWPF.Somnia.Views.Pages;

// Yerel Veriler ve Google Entegrasyonu sayfası arka plan kodu.
// Code-behind for Local Data & Google Integration page (file dialogs only).
public partial class LocalDataPage : Page
{
    public LocalDataPage()
    {
        InitializeComponent();
    }

    private LocalDataViewModel ViewModel => (LocalDataViewModel)DataContext;

    private async void ImportClientSecret_Click(object sender, RoutedEventArgs e)
    {
        OpenFileDialog dialog = new()
        {
            CheckFileExists = true,
            Filter = "Google OAuth JSON (*.json)|*.json|Tüm dosyalar (*.*)|*.*",
            Multiselect = false,
            Title = "Google OAuth client_secret.json dosyasını seçin"
        };
        if (dialog.ShowDialog(Window.GetWindow(this)) != true)
        {
            return;
        }

        await ViewModel.ImportClientSecretFileAsync(dialog.FileName);
    }

    private async void CreateBackup_Click(object sender, RoutedEventArgs e)
    {
        SaveFileDialog dialog = new()
        {
            AddExtension = true,
            DefaultExt = ".db",
            Filter = (string)FindResource("SomniaLocalDataBackupFileFilter"),
            OverwritePrompt = true,
            Title = (string)FindResource("SomniaLocalDataSaveDialogTitle")
        };
        if (dialog.ShowDialog(Window.GetWindow(this)) != true)
        {
            return;
        }

        await ViewModel.CreateBackupAsync(dialog.FileName);
    }

    private async void RestoreBackup_Click(object sender, RoutedEventArgs e)
    {
        OpenFileDialog dialog = new()
        {
            CheckFileExists = true,
            Filter = (string)FindResource("SomniaLocalDataBackupFileFilter"),
            Multiselect = false,
            Title = (string)FindResource("SomniaLocalDataOpenDialogTitle")
        };
        if (dialog.ShowDialog(Window.GetWindow(this)) != true)
        {
            return;
        }

        MessageBoxResult confirmation = MessageBox.Show(
            Window.GetWindow(this),
            (string)FindResource("SomniaLocalDataRestoreConfirm"),
            (string)FindResource("SomniaLocalDataRestoreConfirmTitle"),
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (confirmation != MessageBoxResult.Yes)
        {
            return;
        }

        await ViewModel.RestoreBackupAsync(dialog.FileName);
    }
}
