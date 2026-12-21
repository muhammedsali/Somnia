using System.Windows;
using System.Windows.Controls;
using FluentFlyoutWPF.Somnia.ViewModels;
using Microsoft.Win32;

namespace FluentFlyoutWPF.Somnia.Views.Pages;

public partial class LocalDataPage : Page
{
    public LocalDataPage()
    {
        InitializeComponent();
    }

    private LocalDataViewModel ViewModel => (LocalDataViewModel)DataContext;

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
