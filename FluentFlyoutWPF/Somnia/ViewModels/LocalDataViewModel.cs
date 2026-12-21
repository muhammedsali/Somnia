using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using FluentFlyoutWPF.Somnia.Data;
using Microsoft.Data.Sqlite;
using NLog;

namespace FluentFlyoutWPF.Somnia.ViewModels;

public partial class LocalDataViewModel : ObservableObject
{
    private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
    private readonly SomniaBackupService backupService;
    private readonly Func<string, string> getResource;

    public LocalDataViewModel(SomniaBackupService backupService)
        : this(backupService, key => (string)System.Windows.Application.Current.FindResource(key))
    {
    }

    internal LocalDataViewModel(SomniaBackupService backupService, Func<string, string> getResource)
    {
        this.backupService = backupService;
        this.getResource = getResource;
    }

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
        StatusMessage = getResource("SomniaLocalDataProgress");
        try
        {
            await operation();
            StatusMessage = getResource(successResourceKey);
        }
        catch (Exception exception) when (
            exception is IOException or InvalidDataException or UnauthorizedAccessException or SqliteException
                or ArgumentException or InvalidOperationException or NotSupportedException)
        {
            Logger.Error(exception, "Somnia local data operation failed.");
            string failure = getResource("SomniaLocalDataOperationFailed");
            StatusMessage = $"{failure}{Environment.NewLine}{exception.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
