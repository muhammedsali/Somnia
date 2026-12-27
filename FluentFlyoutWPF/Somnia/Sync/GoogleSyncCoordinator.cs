using System.Net.Http;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Data;
using FluentFlyoutWPF.Somnia.Sync.Gateways;
using FluentFlyoutWPF.Somnia.Sync.Interfaces;
using Google.Apis.Auth.OAuth2;
using Microsoft.EntityFrameworkCore;
using NLog;

namespace FluentFlyoutWPF.Somnia.Sync;

// Aktif Google modüllerini (Takvim, Görevler, Notlar) sıralı ve hataya dayanıklı biçimde senkronize eder.
// Coordinates bidirectional sync across enabled Google modules (Calendar, Tasks, Notes) with fault isolation.
public sealed class GoogleSyncCoordinator : IGoogleSyncCoordinator
{
    private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

    private readonly IGoogleAuthService authService;
    private readonly GoogleCalendarSyncService calendarSync;
    private readonly GoogleTasksSyncService tasksSync;
    private readonly GoogleDriveNotesSyncService notesSync;
    private readonly Func<UserCredential, IGoogleCalendarGateway> calendarGatewayFactory;
    private readonly Func<UserCredential, IGoogleTasksGateway> tasksGatewayFactory;
    private readonly Func<UserCredential, IGoogleDriveGateway> driveGatewayFactory;

    public GoogleSyncCoordinator(
        IGoogleAuthService authService,
        IDbContextFactory<SomniaDbContext> dbContextFactory)
        : this(
            authService,
            new GoogleCalendarSyncService(dbContextFactory),
            new GoogleTasksSyncService(dbContextFactory),
            new GoogleDriveNotesSyncService(dbContextFactory),
            credential => new GoogleCalendarApiGateway(credential),
            credential => new GoogleTasksApiGateway(credential),
            credential => new GoogleDriveApiGateway(credential))
    {
    }

    internal GoogleSyncCoordinator(
        IGoogleAuthService authService,
        GoogleCalendarSyncService calendarSync,
        GoogleTasksSyncService tasksSync,
        GoogleDriveNotesSyncService notesSync,
        Func<UserCredential, IGoogleCalendarGateway> calendarGatewayFactory,
        Func<UserCredential, IGoogleTasksGateway> tasksGatewayFactory,
        Func<UserCredential, IGoogleDriveGateway> driveGatewayFactory)
    {
        this.authService = authService;
        this.calendarSync = calendarSync;
        this.tasksSync = tasksSync;
        this.notesSync = notesSync;
        this.calendarGatewayFactory = calendarGatewayFactory;
        this.tasksGatewayFactory = tasksGatewayFactory;
        this.driveGatewayFactory = driveGatewayFactory;
    }

    public async Task<GoogleSyncReport> SyncNowAsync(CancellationToken cancellationToken = default)
    {
        GoogleConnectionStatus status = await authService.GetStatusAsync(cancellationToken);
        if (!status.IsConnected)
        {
            return new GoogleSyncReport(
                DateTimeOffset.Now,
                OverallSuccess: false,
                "Google hesabı bağlı değil. Senkronizasyon için önce Yerel Veriler & Google bölümünden bağlanın.",
                []);
        }

        UserCredential? credential;
        try
        {
            credential = await authService.GetValidCredentialAsync(cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            Logger.Warn(ex, "Offline during Google token refresh.");
            return new GoogleSyncReport(
                DateTimeOffset.Now,
                OverallSuccess: false,
                "İnternet bağlantısı yok — yerel verilerinizle çalışmaya devam edebilirsiniz.",
                []);
        }

        if (credential is null)
        {
            return new GoogleSyncReport(
                DateTimeOffset.Now,
                OverallSuccess: false,
                "Google oturumunun süresi dolmuş. Lütfen hesabınızı yeniden bağlayın.",
                []);
        }

        List<ModuleSyncStats> stats = [];

        if (status.Settings.SyncCalendar)
        {
            stats.Add(await RunModuleAsync(
                "Takvim",
                async ct =>
                {
                    IGoogleCalendarGateway gateway = calendarGatewayFactory(credential);
                    try
                    {
                        return await calendarSync.SyncAsync(gateway, ct);
                    }
                    finally
                    {
                        (gateway as IDisposable)?.Dispose();
                    }
                },
                cancellationToken));
        }

        if (status.Settings.SyncTasks)
        {
            stats.Add(await RunModuleAsync(
                "Görevler",
                async ct =>
                {
                    IGoogleTasksGateway gateway = tasksGatewayFactory(credential);
                    try
                    {
                        return await tasksSync.SyncAsync(gateway, ct);
                    }
                    finally
                    {
                        (gateway as IDisposable)?.Dispose();
                    }
                },
                cancellationToken));
        }

        if (status.Settings.SyncNotes)
        {
            stats.Add(await RunModuleAsync(
                "Notlar",
                async ct =>
                {
                    IGoogleDriveGateway gateway = driveGatewayFactory(credential);
                    try
                    {
                        return await notesSync.SyncAsync(gateway, ct);
                    }
                    finally
                    {
                        (gateway as IDisposable)?.Dispose();
                    }
                },
                cancellationToken));
        }

        if (stats.Count == 0)
        {
            return new GoogleSyncReport(
                DateTimeOffset.Now,
                OverallSuccess: true,
                "Senkronizasyon için etkinleştirilmiş bir modül yok.",
                stats);
        }

        bool allSucceeded = stats.All(item => item.Succeeded);
        int totalPushed = stats.Sum(item => item.PushedCount);
        int totalPulled = stats.Sum(item => item.PulledCount);
        int totalDeleted = stats.Sum(item => item.DeletedCount);

        string summary = allSucceeded
            ? $"Senkronizasyon tamamlandı: {totalPushed} gönderildi, {totalPulled} alındı, {totalDeleted} silindi."
            : $"Kısmi senkronizasyon: {string.Join(" | ", stats.Where(s => !s.Succeeded).Select(s => $"{s.ModuleName}: {s.ErrorMessage}"))}";

        DateTimeOffset completedAt = DateTimeOffset.Now;
        await authService.RecordSyncResultAsync(completedAt, summary, cancellationToken);
        return new GoogleSyncReport(completedAt, allSucceeded, summary, stats);
    }

    private static async Task<ModuleSyncStats> RunModuleAsync(
        string moduleName,
        Func<CancellationToken, Task<ModuleSyncStats>> action,
        CancellationToken cancellationToken)
    {
        try
        {
            return await action(cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            Logger.Warn(ex, "Network error while syncing {Module}.", moduleName);
            return new ModuleSyncStats(moduleName, 0, 0, 0, Succeeded: false, "İnternet bağlantısı yok.");
        }
        catch (Exception ex)
        {
            Logger.Error(ex, "Google sync failed for {Module}.", moduleName);
            return new ModuleSyncStats(moduleName, 0, 0, 0, Succeeded: false, ex.Message);
        }
    }
}
