using FluentFlyoutWPF.Somnia.Contracts;

namespace FluentFlyoutWPF.Somnia.Sync.Interfaces;

// Tüm aktif Google modüllerini tek bir akışta senkronize eden orkestratör arayüzü.
// Orchestrator contract synchronizing all enabled Google modules in one pass.
public interface IGoogleSyncCoordinator
{
    Task<GoogleSyncReport> SyncNowAsync(CancellationToken cancellationToken = default);
}
