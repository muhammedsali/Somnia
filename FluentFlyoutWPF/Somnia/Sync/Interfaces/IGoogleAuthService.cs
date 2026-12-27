using FluentFlyoutWPF.Somnia.Contracts;
using Google.Apis.Auth.OAuth2;

namespace FluentFlyoutWPF.Somnia.Sync.Interfaces;

// Google OAuth 2.0 kimlik doğrulama ve bağlantı durumu yönetimi sözleşmesi.
// Contract for Google OAuth 2.0 desktop authentication and connection status management.
public interface IGoogleAuthService
{
    Task<GoogleConnectionStatus> GetStatusAsync(CancellationToken cancellationToken = default);

    Task SaveCredentialsAsync(GoogleCredentialsConfig config, CancellationToken cancellationToken = default);

    Task<GoogleCredentialsConfig> ImportClientSecretFileAsync(string filePath, CancellationToken cancellationToken = default);

    Task ClearCredentialsAsync(CancellationToken cancellationToken = default);

    Task<GoogleConnectionStatus> ConnectAsync(CancellationToken cancellationToken = default);

    Task DisconnectAsync(CancellationToken cancellationToken = default);

    Task<UserCredential?> GetValidCredentialAsync(CancellationToken cancellationToken = default);

    Task UpdateSyncSettingsAsync(GoogleSyncSettings settings, CancellationToken cancellationToken = default);

    Task RecordSyncResultAsync(DateTimeOffset completedAt, string summary, CancellationToken cancellationToken = default);
}
