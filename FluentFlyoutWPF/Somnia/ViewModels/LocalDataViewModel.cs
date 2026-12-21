using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using FluentFlyoutWPF.Somnia.Data;
using Microsoft.Data.Sqlite;

namespace FluentFlyoutWPF.Somnia.ViewModels;

public partial class LocalDataViewModel(SomniaBackupService backupService) : ObservableObject
{
    [ObservableProperty]
    private bool isBusy;

    [ObservableProperty]
    private string statusMessage = string.Empty;

    public bool CanStartOperation => !IsBusy;

    public Task CreateBackupAsync(string destinationPath) =>
        RunOperationAsync(
            () => backupService.CreateBackupAsync(destinationPath),
            "SomniaLocalDataBackupComplete");

    public Task RestoreBackupAsync(string sourcePath) =>
        RunOperationAsync(
            () => backupService.RestoreBackupAsync(sourcePath),
            "SomniaLocalDataRestoreComplete");

    partial void OnIsBusyChanged(bool value) =>
        OnPropertyChanged(nameof(CanStartOperation));

    private async Task RunOperationAsync(Func<Task> operation, string successResourceKey)
    {
        IsBusy = true;
        StatusMessage = (string)System.Windows.Application.Current.FindResource("SomniaLocalDataProgress");
        try
        {
            await operation();
            StatusMessage = (string)System.Windows.Application.Current.FindResource(successResourceKey);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or SqliteException or ArgumentException or InvalidOperationException)
        {
            string failure = (string)System.Windows.Application.Current.FindResource("SomniaLocalDataOperationFailed");
            StatusMessage = $"{failure}{Environment.NewLine}{exception.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
