using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Data;
using FluentFlyoutWPF.Somnia.Services;
using FluentFlyoutWPF.Somnia.Sync.Interfaces;
using Microsoft.Data.Sqlite;
using NLog;

namespace FluentFlyoutWPF.Somnia.ViewModels;

// Yerel SQLite yedekleme/geri yükleme ve Google OAuth 2.0 + çift yönlü senkronizasyon yönetimi ViewModel'i.
// ViewModel managing local SQLite backup/restore and Google OAuth 2.0 + two-way synchronization.
public partial class LocalDataViewModel : ObservableObject
{
    private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
    private readonly SomniaBackupService backupService;
    private readonly IGoogleAuthService? googleAuthService;
    private readonly IGoogleSyncCoordinator? googleSyncCoordinator;
    private readonly Func<string, string> getResource;
    private bool suppressSettingsSave;

    public LocalDataViewModel(
        SomniaBackupService backupService,
        IGoogleAuthService? googleAuthService = null,
        IGoogleSyncCoordinator? googleSyncCoordinator = null)
        : this(
            backupService,
            key => (string)System.Windows.Application.Current.FindResource(key),
            googleAuthService,
            googleSyncCoordinator)
    {
    }

    internal LocalDataViewModel(
        SomniaBackupService backupService,
        Func<string, string> getResource,
        IGoogleAuthService? googleAuthService = null,
        IGoogleSyncCoordinator? googleSyncCoordinator = null)
    {
        this.backupService = backupService;
        this.getResource = getResource;
        this.googleAuthService = googleAuthService;
        this.googleSyncCoordinator = googleSyncCoordinator;
    }

    [ObservableProperty]
    private bool isBusy;

    [ObservableProperty]
    private string statusMessage = string.Empty;

    [ObservableProperty]
    private bool hasGoogleNotification;

    [ObservableProperty]
    private string googleNotificationTitle = "Google Entegrasyonu";

    [ObservableProperty]
    private string googleNotificationMessage = string.Empty;

    [ObservableProperty]
    private bool isGoogleNotificationError;

    [ObservableProperty]
    private bool hasClientCredentials;

    [ObservableProperty]
    private bool isGoogleConnected;

    [ObservableProperty]
    private string connectedAccountDisplay = "Bağlı Google hesabı yok";

    [ObservableProperty]
    private string lastSyncedDisplay = "Henüz senkronize edilmedi";

    [ObservableProperty]
    private string lastSyncSummary = string.Empty;

    [ObservableProperty]
    private string manualClientId = string.Empty;

    [ObservableProperty]
    private string manualClientSecret = string.Empty;

    [ObservableProperty]
    private bool syncCalendarEnabled = true;

    [ObservableProperty]
    private bool syncTasksEnabled = true;

    [ObservableProperty]
    private bool syncNotesEnabled = true;

    [ObservableProperty]
    private IReadOnlyList<ModuleSyncStats> lastSyncModules = [];

    public bool CanStartOperation => !IsBusy;

    public bool CanConnectGoogle => !IsBusy && HasClientCredentials && !IsGoogleConnected;

    public bool CanSyncGoogle => !IsBusy && IsGoogleConnected;

    public Task CreateBackupAsync(string destinationPath) =>
        RunOperationAsync(
            () => backupService.CreateBackupAsync(destinationPath),
            "SomniaLocalDataBackupComplete");

    public Task RestoreBackupAsync(string sourcePath) =>
        RunOperationAsync(
            () => backupService.RestoreBackupAsync(sourcePath),
            "SomniaLocalDataRestoreComplete");

    public async Task LoadGoogleStatusAsync(CancellationToken cancellationToken = default)
    {
        if (googleAuthService is null)
        {
            return;
        }

        GoogleConnectionStatus status = await googleAuthService.GetStatusAsync(cancellationToken);
        ApplyGoogleStatus(status);
    }

    public async Task ImportClientSecretFileAsync(string jsonFilePath, CancellationToken cancellationToken = default)
    {
        if (googleAuthService is null)
        {
            return;
        }

        IsBusy = true;
        try
        {
            await googleAuthService.ImportClientSecretFileAsync(jsonFilePath, cancellationToken);
            await LoadGoogleStatusAsync(cancellationToken);
            ShowGoogleMessage(
                "Kimlik Bilgileri Kaydedildi",
                "client_secret.json doğrulandı ve Windows DPAPI ile şifrelenerek güvenle kaydedildi.",
                isError: false);
        }
        catch (Exception ex)
        {
            Logger.Error(ex, "Failed to import Google client_secret.json.");
            ShowGoogleMessage("Dosya Okunamadı", ex.Message, isError: true);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task SaveManualCredentialsAsync()
    {
        if (googleAuthService is null)
        {
            return;
        }

        IsBusy = true;
        try
        {
            await googleAuthService.SaveCredentialsAsync(
                new GoogleCredentialsConfig(ManualClientId, ManualClientSecret));
            ManualClientId = string.Empty;
            ManualClientSecret = string.Empty;
            await LoadGoogleStatusAsync();
            ShowGoogleMessage(
                "Kimlik Bilgileri Kaydedildi",
                "Google OAuth Client ID ve Client Secret Windows DPAPI ile şifrelenerek saklandı.",
                isError: false);
        }
        catch (Exception ex)
        {
            ShowGoogleMessage("Geçersiz Kimlik Bilgisi", ex.Message, isError: true);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ClearCredentialsAsync()
    {
        if (googleAuthService is null)
        {
            return;
        }

        IsBusy = true;
        try
        {
            await googleAuthService.ClearCredentialsAsync();
            await LoadGoogleStatusAsync();
            ShowGoogleMessage(
                "Kimlik Bilgileri Temizlendi",
                "Kayıtlı Google OAuth anahtarları ve tokenlar kaldırıldı. Yerel SQLite verileriniz korundu.",
                isError: false);
        }
        catch (Exception ex)
        {
            ShowGoogleMessage("Temizleme Hatası", ex.Message, isError: true);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ConnectGoogleAsync()
    {
        if (googleAuthService is null)
        {
            return;
        }

        IsBusy = true;
        try
        {
            GoogleConnectionStatus status = await googleAuthService.ConnectAsync();
            ApplyGoogleStatus(status);
            ShowGoogleMessage(
                "Google Hesabı Bağlandı",
                string.IsNullOrWhiteSpace(status.AccountEmail)
                    ? "Google hesabınız OAuth 2.0 ile başarıyla bağlandı."
                    : $"{status.AccountEmail} hesabı başarıyla bağlandı.",
                isError: false);
        }
        catch (Exception ex)
        {
            Logger.Error(ex, "Google OAuth connection failed.");
            ShowGoogleMessage("Bağlantı Başarısız", ex.Message, isError: true);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task DisconnectGoogleAsync()
    {
        if (googleAuthService is null)
        {
            return;
        }

        IsBusy = true;
        try
        {
            await googleAuthService.DisconnectAsync();
            LastSyncModules = [];
            await LoadGoogleStatusAsync();
            ShowGoogleMessage(
                "Bağlantı Kesildi",
                "Google hesabı bağlantısı sonlandırıldı. Yerel verilerinizle çevrimdışı çalışmaya devam edebilirsiniz.",
                isError: false);
        }
        catch (Exception ex)
        {
            ShowGoogleMessage("Bağlantı Kesme Hatası", ex.Message, isError: true);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task SyncNowAsync()
    {
        if (googleSyncCoordinator is null)
        {
            return;
        }

        IsBusy = true;
        try
        {
            GoogleSyncReport report = await googleSyncCoordinator.SyncNowAsync();
            LastSyncModules = report.Modules;
            await LoadGoogleStatusAsync();
            ShowGoogleMessage(
                report.OverallSuccess ? "Senkronizasyon Tamamlandı" : "Senkronizasyon Uyarısı",
                report.SummaryMessage,
                isError: !report.OverallSuccess);
        }
        catch (Exception ex)
        {
            Logger.Error(ex, "Google sync execution failed.");
            ShowGoogleMessage("Senkronizasyon Hatası", ex.Message, isError: true);
        }
        finally
        {
            IsBusy = false;
        }
    }

    partial void OnIsBusyChanged(bool value) => NotifyGoogleCommandStates();

    partial void OnHasClientCredentialsChanged(bool value) => NotifyGoogleCommandStates();

    partial void OnIsGoogleConnectedChanged(bool value) => NotifyGoogleCommandStates();

    partial void OnSyncCalendarEnabledChanged(bool value) => _ = PersistSyncSettingsAsync();

    partial void OnSyncTasksEnabledChanged(bool value) => _ = PersistSyncSettingsAsync();

    partial void OnSyncNotesEnabledChanged(bool value) => _ = PersistSyncSettingsAsync();

    private void NotifyGoogleCommandStates()
    {
        OnPropertyChanged(nameof(CanStartOperation));
        OnPropertyChanged(nameof(CanConnectGoogle));
        OnPropertyChanged(nameof(CanSyncGoogle));
    }

    private void ApplyGoogleStatus(GoogleConnectionStatus status)
    {
        suppressSettingsSave = true;
        try
        {
            HasClientCredentials = status.HasClientCredentials;
            IsGoogleConnected = status.IsConnected;
            ConnectedAccountDisplay = status.IsConnected
                ? (string.IsNullOrWhiteSpace(status.AccountEmail) ? "Bağlı Google Hesabı" : status.AccountEmail)
                : "Bağlı Google hesabı yok";
            LastSyncedDisplay = status.LastSyncedAt is DateTimeOffset last
                ? SomniaFormatters.FormatDateTime(last)
                : "Henüz senkronize edilmedi";
            LastSyncSummary = status.LastSyncSummary ?? string.Empty;
            SyncCalendarEnabled = status.Settings.SyncCalendar;
            SyncTasksEnabled = status.Settings.SyncTasks;
            SyncNotesEnabled = status.Settings.SyncNotes;
        }
        finally
        {
            suppressSettingsSave = false;
        }
    }

    private async Task PersistSyncSettingsAsync()
    {
        if (suppressSettingsSave || googleAuthService is null)
        {
            return;
        }

        try
        {
            await googleAuthService.UpdateSyncSettingsAsync(new GoogleSyncSettings(
                SyncCalendarEnabled,
                SyncTasksEnabled,
                SyncNotesEnabled));
        }
        catch (Exception ex)
        {
            Logger.Warn(ex, "Failed to persist Google sync module toggles.");
        }
    }

    private void ShowGoogleMessage(string title, string message, bool isError)
    {
        GoogleNotificationTitle = title;
        GoogleNotificationMessage = message;
        IsGoogleNotificationError = isError;
        HasGoogleNotification = true;
    }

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
