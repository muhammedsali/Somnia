using System.IO;
using System.Security.Cryptography;
using System.Text;
using FluentFlyoutWPF.Somnia.Sync.Interfaces;
using Google.Apis.Json;
using Google.Apis.Util.Store;

namespace FluentFlyoutWPF.Somnia.Sync;

// Google OAuth tokenlarını diskte Windows DPAPI ile şifreli olarak saklayan IDataStore uygulaması.
// Google IDataStore implementation persisting OAuth tokens encrypted at rest via Windows DPAPI.
public sealed class DpapiGoogleDataStore : IDataStore
{
    private readonly string storageDirectory;
    private readonly IDataProtectionService protectionService;

    public DpapiGoogleDataStore(string storageDirectory, IDataProtectionService protectionService)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storageDirectory);
        ArgumentNullException.ThrowIfNull(protectionService);
        this.storageDirectory = Path.GetFullPath(storageDirectory);
        this.protectionService = protectionService;
        Directory.CreateDirectory(this.storageDirectory);
    }

    public Task StoreAsync<T>(string key, T value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        string filePath = GetFilePath<T>(key);
        string serialized = NewtonsoftJsonSerializer.Instance.Serialize(value);
        byte[] encrypted = protectionService.Protect(Encoding.UTF8.GetBytes(serialized));
        Directory.CreateDirectory(storageDirectory);
        File.WriteAllBytes(filePath, encrypted);
        return Task.CompletedTask;
    }

    public Task DeleteAsync<T>(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        string filePath = GetFilePath<T>(key);
        if (File.Exists(filePath))
        {
            File.Delete(filePath);
        }

        return Task.CompletedTask;
    }

    public Task<T> GetAsync<T>(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        string filePath = GetFilePath<T>(key);
        if (!File.Exists(filePath))
        {
            return Task.FromResult(default(T)!);
        }

        try
        {
            byte[] encrypted = File.ReadAllBytes(filePath);
            byte[] plain = protectionService.Unprotect(encrypted);
            string json = Encoding.UTF8.GetString(plain);
            T? deserialized = NewtonsoftJsonSerializer.Instance.Deserialize<T>(json);
            return Task.FromResult(deserialized!);
        }
        catch (CryptographicException)
        {
            // Bozulmuş veya farklı kullanıcıya ait şifreli dosya güvenle yok sayılır.
            // Corrupted or foreign-user encrypted token files are safely ignored.
            return Task.FromResult(default(T)!);
        }
    }

    public Task ClearAsync()
    {
        if (!Directory.Exists(storageDirectory))
        {
            return Task.CompletedTask;
        }

        foreach (string file in Directory.GetFiles(storageDirectory, "*.token.dpapi"))
        {
            File.Delete(file);
        }

        return Task.CompletedTask;
    }

    private string GetFilePath<T>(string key)
    {
        string rawName = $"{typeof(T).FullName}-{key}";
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(rawName));
        string safeFileName = $"{Convert.ToHexString(hash)}.token.dpapi";
        return Path.Combine(storageDirectory, safeFileName);
    }
}
