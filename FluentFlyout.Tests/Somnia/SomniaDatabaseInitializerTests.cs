using System.IO;
using FluentFlyoutWPF.Somnia.Data;
using FluentFlyoutWPF.Somnia.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Xunit;

namespace FluentFlyout.Tests.Somnia;

public sealed class SomniaDatabaseInitializerTests
{
    [Fact]
    public void GetDatabasePath_UsesSomniaFolderUnderLocalAppData()
    {
        string localAppDataPath = Path.Combine("users", "test", "AppData", "Local");

        string databasePath = SomniaDatabase.GetDatabasePath(localAppDataPath);

        Assert.Equal(Path.Combine(localAppDataPath, "Somnia", "somnia.db"), databasePath);
    }

    [Fact]
    public async Task InitializeAsync_FirstRunSeedsEightWorkingModulesAndFiveInstalled()
    {
        using DatabaseWorkspace workspace = new();
        SomniaDatabaseInitializer initializer = CreateInitializer(workspace.DatabasePath);

        await initializer.InitializeAsync();

        using SomniaDbContext context = SomniaDatabase.CreateFactory(workspace.DatabasePath).CreateDbContext();
        Assert.Equal(8, await context.OrbitModules.CountAsync());
        Assert.Equal(5, await context.OrbitModules.CountAsync(module => module.IsInstalled));
        Assert.Empty(Directory.GetFiles(workspace.DirectoryPath, "somnia.db.*.bak"));
        Assert.Equal(SomniaDefaults.MaxOrbitSlots, 8);
        Assert.Equal(SomniaDefaults.InitialWaterTargetMl, 2500);
    }

    [Fact]
    public async Task InitializeAsync_SeedsDefaultBudgetCategoriesWithoutUserLimits()
    {
        using DatabaseWorkspace workspace = new();
        SomniaDatabaseInitializer initializer = CreateInitializer(workspace.DatabasePath);

        await initializer.InitializeAsync();

        using SomniaDbContext context = SomniaDatabase.CreateFactory(workspace.DatabasePath).CreateDbContext();
        List<BudgetCategoryEntity> categories = await context.BudgetCategories.OrderBy(category => category.DisplayOrder).ToListAsync();

        Assert.Equal(4, categories.Count);
        Assert.All(categories, category => Assert.Null(category.BudgetLimit));
        Assert.All(categories, category => Assert.False(string.IsNullOrWhiteSpace(category.Name)));
    }

    [Fact]
    public async Task InitializeAsync_DoesNotSeedDemoPersonalRecords()
    {
        using DatabaseWorkspace workspace = new();
        SomniaDatabaseInitializer initializer = CreateInitializer(workspace.DatabasePath);

        await initializer.InitializeAsync();

        using SomniaDbContext context = SomniaDatabase.CreateFactory(workspace.DatabasePath).CreateDbContext();
        Assert.Empty(await context.NoteFolders.ToListAsync());
        Assert.Empty(await context.Notes.ToListAsync());
        Assert.Empty(await context.NoteChecklistItems.ToListAsync());
        Assert.Empty(await context.FinanceTransactions.ToListAsync());
        Assert.Empty(await context.WaterDayGoals.ToListAsync());
        Assert.Empty(await context.WaterIntakes.ToListAsync());
        Assert.Empty(await context.Tasks.ToListAsync());
        Assert.Empty(await context.CalendarEvents.ToListAsync());
        Assert.Empty(await context.SomniaPreferences.ToListAsync());
    }

    [Fact]
    public async Task Data_SurvivesNewContextAndProcessLikeRestart()
    {
        using DatabaseWorkspace workspace = new();
        await CreateInitializer(workspace.DatabasePath).InitializeAsync();
        IDbContextFactory<SomniaDbContext> firstFactory = SomniaDatabase.CreateFactory(workspace.DatabasePath);

        using (SomniaDbContext context = firstFactory.CreateDbContext())
        {
            context.NoteFolders.Add(new NoteFolderEntity { Name = "Personal", DisplayOrder = 0 });
            await context.SaveChangesAsync();
        }

        IDbContextFactory<SomniaDbContext> restartedFactory = SomniaDatabase.CreateFactory(workspace.DatabasePath);
        using SomniaDbContext restartedContext = restartedFactory.CreateDbContext();

        Assert.Equal("Personal", await restartedContext.NoteFolders.Select(folder => folder.Name).SingleAsync());
    }

    [Fact]
    public async Task InitializeAsync_MigrationFailurePreservesDatabaseAndReportsError()
    {
        using DatabaseWorkspace workspace = new();
        IDbContextFactory<SomniaDbContext> factory = SomniaDatabase.CreateFactory(workspace.DatabasePath);

        using (SomniaDbContext existingContext = factory.CreateDbContext())
        {
            await existingContext.Database.EnsureCreatedAsync();
            existingContext.SomniaPreferences.Add(new SomniaPreferenceEntity
            {
                Key = "migration-marker",
                Value = "preserved"
            });
            await existingContext.SaveChangesAsync();
        }

        SomniaDatabaseInitializer initializer = CreateInitializer(workspace.DatabasePath);

        await Assert.ThrowsAnyAsync<Exception>(() => initializer.InitializeAsync());

        using SomniaDbContext reopenedContext = factory.CreateDbContext();
        SomniaPreferenceEntity marker = await reopenedContext.SomniaPreferences.SingleAsync();
        Assert.Equal("migration-marker", marker.Key);
        Assert.Equal("preserved", marker.Value);
        Assert.NotEmpty(Directory.GetFiles(workspace.DirectoryPath, "somnia.db.*.bak"));
    }

    private static SomniaDatabaseInitializer CreateInitializer(string databasePath) =>
        new(SomniaDatabase.CreateFactory(databasePath), new SomniaBackupService(databasePath));

    private sealed class DatabaseWorkspace : IDisposable
    {
        public DatabaseWorkspace()
        {
            DirectoryPath = Path.Combine(
                Environment.CurrentDirectory,
                ".somnia-test-data",
                Guid.NewGuid().ToString("N"));
            DatabasePath = Path.Combine(DirectoryPath, "somnia.db");
            Directory.CreateDirectory(DirectoryPath);
        }

        public string DirectoryPath { get; }

        public string DatabasePath { get; }

        public void Dispose()
        {
            SqliteConnection.ClearAllPools();
            if (Directory.Exists(DirectoryPath))
            {
                Directory.Delete(DirectoryPath, recursive: true);
            }
        }
    }
}
