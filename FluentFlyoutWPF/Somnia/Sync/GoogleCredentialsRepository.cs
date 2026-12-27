using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Sync.Interfaces;

namespace FluentFlyoutWPF.Somnia.Sync;

// Google OAuth istemci kimlik bilgilerini (client_secret.json veya manuel giriş) DPAPI ile şifreli saklar.
// Persists Google OAuth client credentials (from client_secret.json or manual input) encrypted via DPAPI.
public sealed class GoogleCredentialsRepository(
    string storageDirectory,
    IDataProtectionService protectionService)
{
    private readonly string credentialsPath = Path.Combine(Path.GetFullPath(storageDirectory), "client-credentials.dpapi");

    public bool HasCredentials() => File.Exists(credentialsPath);

    public GoogleCredentialsConfig? Load()
    {
        if (!File.Exists(credentialsPath))
        {
            return null;
        }

        try
        {
            byte[] encrypted = File.ReadAllBytes(credentialsPath);
            byte[] plain = protectionService.Unprotect(encrypted);
            GoogleCredentialsConfig? config = JsonSerializer.Deserialize<GoogleCredentialsConfig>(plain);
            if (config is null ||
                string.IsNullOrWhiteSpace(config.ClientId) ||
                string.IsNullOrWhiteSpace(config.ClientSecret))
            {
                return null;
            }

            return config;
        }
        catch (Exception ex) when (ex is CryptographicException or JsonException or IOException)
        {
            return null;
        }
    }

    public void Save(GoogleCredentialsConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (string.IsNullOrWhiteSpace(config.ClientId) || string.IsNullOrWhiteSpace(config.ClientSecret))
        {
            throw new ArgumentException("Client ID ve Client Secret boş olamaz.", nameof(config));
        }

        GoogleCredentialsConfig normalized = new(config.ClientId.Trim(), config.ClientSecret.Trim());
        string directory = Path.GetDirectoryName(credentialsPath)!;
        Directory.CreateDirectory(directory);
        byte[] jsonBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(normalized));
        byte[] encrypted = protectionService.Protect(jsonBytes);
        File.WriteAllBytes(credentialsPath, encrypted);
    }

    public void Clear()
    {
        if (File.Exists(credentialsPath))
        {
            File.Delete(credentialsPath);
        }
    }

    // Google Cloud Console'dan indirilen client_secret.json dosyasını doğrular ve ayrıştırır.
    // Validates and parses a Google Cloud Console Desktop client_secret.json file.
    public static GoogleCredentialsConfig ParseClientSecretJson(string jsonContent)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jsonContent);
        using JsonDocument doc = JsonDocument.Parse(jsonContent);
        JsonElement root = doc.RootElement;

        JsonElement section;
        if (root.TryGetProperty("installed", out JsonElement installed))
        {
            section = installed;
        }
        else if (root.TryGetProperty("web", out JsonElement web))
        {
            section = web;
        }
        else
        {
            section = root;
        }

        string? clientId = section.TryGetProperty("client_id", out JsonElement idProp)
            ? idProp.GetString()
            : null;
        string? clientSecret = section.TryGetProperty("client_secret", out JsonElement secretProp)
            ? secretProp.GetString()
            : null;

        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
        {
            throw new InvalidDataException(
                "Seçilen JSON dosyası geçerli bir Google OAuth 'installed' istemci kimliği (client_id / client_secret) içermiyor.");
        }

        return new GoogleCredentialsConfig(clientId.Trim(), clientSecret.Trim());
    }
}
