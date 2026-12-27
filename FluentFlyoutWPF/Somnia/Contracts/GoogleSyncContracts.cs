namespace FluentFlyoutWPF.Somnia.Contracts;

// Google OAuth istemci kimlik bilgileri modeli. // Google OAuth desktop client credentials model.
public sealed record GoogleCredentialsConfig(
    string ClientId,
    string ClientSecret);

// Modül bazlı Google senkronizasyon tercihleri. // Per-module Google synchronization preferences.
public sealed record GoogleSyncSettings(
    bool SyncCalendar,
    bool SyncTasks,
    bool SyncNotes);

// Mevcut Google bağlantı ve senkronizasyon durumu. // Current Google connection and sync status.
public sealed record GoogleConnectionStatus(
    bool HasClientCredentials,
    bool IsConnected,
    string? AccountEmail,
    DateTimeOffset? LastSyncedAt,
    string? LastSyncSummary,
    GoogleSyncSettings Settings);

// Tek bir modülün çift yönlü senkronizasyon istatistiği. // Two-way synchronization statistics for a single module.
public sealed record ModuleSyncStats(
    string ModuleName,
    int PushedCount,
    int PulledCount,
    int DeletedCount,
    bool Succeeded,
    string? ErrorMessage = null);

// Tüm aktif modüllerin birleşik senkronizasyon raporu. // Combined synchronization report across enabled modules.
public sealed record GoogleSyncReport(
    DateTimeOffset CompletedAt,
    bool OverallSuccess,
    string SummaryMessage,
    IReadOnlyList<ModuleSyncStats> Modules);
