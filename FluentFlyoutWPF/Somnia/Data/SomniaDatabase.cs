using System.IO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace FluentFlyoutWPF.Somnia.Data;

public static class SomniaDatabase
{
    public static string GetDatabasePath(string localAppDataPath) =>
        Path.Combine(localAppDataPath, "Somnia", "somnia.db");

    public static IDbContextFactory<SomniaDbContext> CreateFactory(string databasePath)
    {
        string fullPath = Path.GetFullPath(databasePath);
        string? directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        DbContextOptions<SomniaDbContext> options = new DbContextOptionsBuilder<SomniaDbContext>()
            .UseSqlite($"Data Source={fullPath}")
            .Options;
        return new PooledDbContextFactory<SomniaDbContext>(options);
    }
}
