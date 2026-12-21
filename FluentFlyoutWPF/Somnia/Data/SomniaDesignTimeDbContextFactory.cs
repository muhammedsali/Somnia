using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FluentFlyoutWPF.Somnia.Data;

public sealed class SomniaDesignTimeDbContextFactory : IDesignTimeDbContextFactory<SomniaDbContext>
{
    public SomniaDbContext CreateDbContext(string[] args)
    {
        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string databasePath = SomniaDatabase.GetDatabasePath(localAppData);
        DbContextOptions<SomniaDbContext> options = new DbContextOptionsBuilder<SomniaDbContext>()
            .UseSqlite($"Data Source={databasePath}")
            .Options;
        return new SomniaDbContext(options);
    }
}
