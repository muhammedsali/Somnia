using FluentFlyoutWPF.Somnia.Data;
using Microsoft.EntityFrameworkCore;

namespace FluentFlyoutWPF.Somnia;

public sealed class SomniaRuntime(IDbContextFactory<SomniaDbContext> dbContextFactory)
{
    public IDbContextFactory<SomniaDbContext> DbContextFactory { get; } = dbContextFactory;

    public static async Task<SomniaRuntime> CreateAsync(CancellationToken cancellationToken = default)
    {
        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string databasePath = SomniaDatabase.GetDatabasePath(localAppData);
        IDbContextFactory<SomniaDbContext> contextFactory = SomniaDatabase.CreateFactory(databasePath);
        SomniaDatabaseInitializer initializer = new(contextFactory, new SomniaBackupService(databasePath));
        await initializer.InitializeAsync(cancellationToken);
        return new SomniaRuntime(contextFactory);
    }
}
