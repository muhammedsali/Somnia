namespace FluentFlyoutWPF.Somnia.Services.Interfaces;

// SQLite tabanlı kullanıcı tercihleri servis sözleşmesi. // Service contract for SQLite-backed user preferences.
public interface IPreferencesService
{
    Task<string?> GetAsync(string key, CancellationToken cancellationToken = default);

    Task SetAsync(string key, string value, CancellationToken cancellationToken = default);

    Task RemoveAsync(string key, CancellationToken cancellationToken = default);
}
