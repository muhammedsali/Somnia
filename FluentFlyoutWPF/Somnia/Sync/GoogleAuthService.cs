using System.Globalization;
using System.IO;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Services.Interfaces;
using FluentFlyoutWPF.Somnia.Sync.Interfaces;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.Calendar.v3;
using Google.Apis.Drive.v3;
using Google.Apis.Services;
using Google.Apis.Tasks.v1;
using NLog;

namespace FluentFlyoutWPF.Somnia.Sync;

// Masaüstü OAuth 2.0 loopback akışı ve DPAPI token yönetimi sağlayan Google kimlik doğrulama servisi.
// Google authentication service providing Desktop OAuth 2.0 loopback flow and DPAPI token storage.
public sealed class GoogleAuthService : IGoogleAuthService
{
    private const string UserKey = "somnia-default-user";
    private const string PrefAccountEmail = "google.account.email";
    private const string PrefLastSyncedAt = "google.sync.last_at";
    private const string PrefLastSummary = "google.sync.last_summary";
    private const string PrefSyncCalendar = "google.sync.enabled.calendar";
    private const string PrefSyncTasks = "google.sync.enabled.tasks";
    private const string PrefSyncNotes = "google.sync.enabled.notes";

    private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
    private static readonly string[] Scopes =
    [
        CalendarService.Scope.Calendar,
        TasksService.Scope.Tasks,
        DriveService.Scope.DriveFile
    ];

    private readonly IPreferencesService preferencesService;
    private readonly GoogleCredentialsRepository credentialsRepository;
    private readonly DpapiGoogleDataStore tokenStore;

    public GoogleAuthService(
        IPreferencesService preferencesService,
        string authStorageDirectory,
        IDataProtectionService protectionService)
    {
        this.preferencesService = preferencesService;
        credentialsRepository = new GoogleCredentialsRepository(authStorageDirectory, protectionService);
        tokenStore = new DpapiGoogleDataStore(authStorageDirectory, protectionService);
    }

    public async Task<GoogleConnectionStatus> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        bool hasCredentials = credentialsRepository.HasCredentials();
        TokenResponse? storedToken = await tokenStore.GetAsync<TokenResponse>(UserKey);
        bool isConnected = hasCredentials && storedToken is not null &&
                           (!string.IsNullOrWhiteSpace(storedToken.RefreshToken) ||
                            !string.IsNullOrWhiteSpace(storedToken.AccessToken));

        string? email = isConnected
            ? await preferencesService.GetAsync(PrefAccountEmail, cancellationToken)
            : null;

        string? lastSyncedRaw = await preferencesService.GetAsync(PrefLastSyncedAt, cancellationToken);
        DateTimeOffset? lastSyncedAt = DateTimeOffset.TryParse(
            lastSyncedRaw,
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind,
            out DateTimeOffset parsed)
            ? parsed
            : null;

        string? lastSummary = await preferencesService.GetAsync(PrefLastSummary, cancellationToken);
        GoogleSyncSettings settings = await ReadSyncSettingsAsync(cancellationToken);

        return new GoogleConnectionStatus(
            hasCredentials,
            isConnected,
            email,
            lastSyncedAt,
            lastSummary,
            settings);
    }

    public Task SaveCredentialsAsync(GoogleCredentialsConfig config, CancellationToken cancellationToken = default)
    {
        credentialsRepository.Save(config);
        return Task.CompletedTask;
    }

    public async Task<GoogleCredentialsConfig> ImportClientSecretFileAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("Seçilen client_secret.json dosyası bulunamadı.", filePath);
        }

        string content = await File.ReadAllTextAsync(filePath, cancellationToken);
        GoogleCredentialsConfig parsed = GoogleCredentialsRepository.ParseClientSecretJson(content);
        credentialsRepository.Save(parsed);
        return parsed;
    }

    public async Task ClearCredentialsAsync(CancellationToken cancellationToken = default)
    {
        await DisconnectAsync(cancellationToken);
        credentialsRepository.Clear();
    }

    public async Task<GoogleConnectionStatus> ConnectAsync(CancellationToken cancellationToken = default)
    {
        GoogleCredentialsConfig credentials = credentialsRepository.Load()
            ?? throw new InvalidOperationException(
                "Önce Google Cloud Console'dan aldığınız client_secret.json dosyasını seçin veya Client ID/Secret bilgilerini kaydedin.");

        ClientSecrets secrets = new()
        {
            ClientId = credentials.ClientId,
            ClientSecret = credentials.ClientSecret
        };

        // Tarayıcı üzerinden güvenli loopback OAuth 2.0 yetkilendirmesi başlatır.
        // Starts secure browser-based desktop OAuth 2.0 loopback authorization.
        UserCredential userCredential = await GoogleWebAuthorizationBroker.AuthorizeAsync(
            secrets,
            Scopes,
            UserKey,
            cancellationToken,
            tokenStore,
            new LocalServerCodeReceiver());

        string? email = await TryFetchAccountEmailAsync(userCredential, cancellationToken);
        if (!string.IsNullOrWhiteSpace(email))
        {
            await preferencesService.SetAsync(PrefAccountEmail, email, cancellationToken);
        }

        return await GetStatusAsync(cancellationToken);
    }

    public async Task DisconnectAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            UserCredential? existing = await GetValidCredentialAsync(cancellationToken);
            if (existing is not null)
            {
                await existing.RevokeTokenAsync(cancellationToken);
            }
        }
        catch (Exception ex)
        {
            // Çevrimdışıysa uzak iptal başarısız olabilir; yerel token yine de temizlenir.
            // Remote token revocation may fail offline; local encrypted tokens are still wiped.
            Logger.Warn(ex, "Remote Google token revocation skipped.");
        }

        await tokenStore.ClearAsync();
        await preferencesService.RemoveAsync(PrefAccountEmail, cancellationToken);
    }

    public async Task<UserCredential?> GetValidCredentialAsync(CancellationToken cancellationToken = default)
    {
        GoogleCredentialsConfig? config = credentialsRepository.Load();
        if (config is null)
        {
            return null;
        }

        TokenResponse? storedToken = await tokenStore.GetAsync<TokenResponse>(UserKey);
        if (storedToken is null)
        {
            return null;
        }

        GoogleAuthorizationCodeFlow flow = new(new GoogleAuthorizationCodeFlow.Initializer
        {
            ClientSecrets = new ClientSecrets
            {
                ClientId = config.ClientId,
                ClientSecret = config.ClientSecret
            },
            Scopes = Scopes,
            DataStore = tokenStore
        });

        UserCredential credential = new(flow, UserKey, storedToken);
        if (credential.Token.IsStale)
        {
            bool refreshed = await credential.RefreshTokenAsync(cancellationToken);
            if (!refreshed)
            {
                return null;
            }
        }

        return credential;
    }

    public async Task UpdateSyncSettingsAsync(
        GoogleSyncSettings settings,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);
        await preferencesService.SetAsync(PrefSyncCalendar, settings.SyncCalendar ? "true" : "false", cancellationToken);
        await preferencesService.SetAsync(PrefSyncTasks, settings.SyncTasks ? "true" : "false", cancellationToken);
        await preferencesService.SetAsync(PrefSyncNotes, settings.SyncNotes ? "true" : "false", cancellationToken);
    }

    public async Task RecordSyncResultAsync(
        DateTimeOffset completedAt,
        string summary,
        CancellationToken cancellationToken = default)
    {
        await preferencesService.SetAsync(
            PrefLastSyncedAt,
            completedAt.UtcDateTime.ToString("O", CultureInfo.InvariantCulture),
            cancellationToken);
        await preferencesService.SetAsync(PrefLastSummary, summary ?? string.Empty, cancellationToken);
    }

    private async Task<GoogleSyncSettings> ReadSyncSettingsAsync(CancellationToken cancellationToken)
    {
        bool calendar = await ReadBoolPreferenceAsync(PrefSyncCalendar, defaultValue: true, cancellationToken);
        bool tasks = await ReadBoolPreferenceAsync(PrefSyncTasks, defaultValue: true, cancellationToken);
        bool notes = await ReadBoolPreferenceAsync(PrefSyncNotes, defaultValue: true, cancellationToken);
        return new GoogleSyncSettings(calendar, tasks, notes);
    }

    private async Task<bool> ReadBoolPreferenceAsync(string key, bool defaultValue, CancellationToken cancellationToken)
    {
        string? raw = await preferencesService.GetAsync(key, cancellationToken);
        return raw is null ? defaultValue : !string.Equals(raw, "false", StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<string?> TryFetchAccountEmailAsync(
        UserCredential credential,
        CancellationToken cancellationToken)
    {
        try
        {
            using DriveService drive = new(new BaseClientService.Initializer
            {
                HttpClientInitializer = credential,
                ApplicationName = "Somnia"
            });

            AboutResource.GetRequest request = drive.About.Get();
            request.Fields = "user(emailAddress,displayName)";
            var about = await request.ExecuteAsync(cancellationToken);
            return about.User?.EmailAddress;
        }
        catch (Exception ex)
        {
            Logger.Warn(ex, "Could not fetch Google account email from Drive About API.");
            return null;
        }
    }
}
