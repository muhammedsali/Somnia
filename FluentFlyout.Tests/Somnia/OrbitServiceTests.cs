using System.IO;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Data;
using FluentFlyoutWPF.Somnia.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FluentFlyout.Tests.Somnia;

public sealed class OrbitServiceTests
{
    [Fact]
    public async Task GetOrbitAsync_ReturnsInstalledModulesInSlotOrder()
    {
        using DatabaseWorkspace workspace = new();
        await InitializeDatabaseAsync(workspace.DatabasePath);
        OrbitService service = new(SomniaDatabase.CreateFactory(workspace.DatabasePath));

        OrbitOverview orbit = await service.GetOrbitAsync();

        Assert.Equal(SomniaDefaults.MaxOrbitSlots, orbit.MaxSlots);
        Assert.Equal(5, orbit.UsedSlots);
        Assert.Equal(
            new[] { "notes", "finance", "water", "tasks", "calendar" },
            orbit.InstalledModules.Select(module => module.Id));
    }

    [Fact]
    public async Task SetInstalledAsync_PersistsAcrossContexts()
    {
        using DatabaseWorkspace workspace = new();
        await InitializeDatabaseAsync(workspace.DatabasePath);
        OrbitService service = new(SomniaDatabase.CreateFactory(workspace.DatabasePath));

        await service.SetInstalledAsync("notes", false);

        using SomniaDbContext reopenedContext =
            SomniaDatabase.CreateFactory(workspace.DatabasePath).CreateDbContext();
        var module = await reopenedContext.OrbitModules.SingleAsync(item => item.Id == "notes");
        Assert.False(module.IsInstalled);
        Assert.Null(module.OrbitSlot);
    }

    [Fact]
    public async Task SetInstalledAsync_AssignsFirstAvailableSlot()
    {
        using DatabaseWorkspace workspace = new();
        await InitializeDatabaseAsync(workspace.DatabasePath);
        OrbitService service = new(SomniaDatabase.CreateFactory(workspace.DatabasePath));

        await service.SetInstalledAsync("finance", false);
        await service.SetInstalledAsync("focus", true);

        using SomniaDbContext reopenedContext =
            SomniaDatabase.CreateFactory(workspace.DatabasePath).CreateDbContext();
        var module = await reopenedContext.OrbitModules.SingleAsync(item => item.Id == "focus");
        Assert.True(module.IsInstalled);
        Assert.Equal(1, module.OrbitSlot);
    }

    [Fact]
    public async Task SetInstalledAsync_RejectsInstallWhenEightSlotsAreFull()
    {
        using DatabaseWorkspace workspace = new();
        await InitializeDatabaseAsync(workspace.DatabasePath);
        OrbitService service = new(SomniaDatabase.CreateFactory(workspace.DatabasePath));

        await service.SetInstalledAsync("focus", true);
        await service.SetInstalledAsync("habits", true);
        await service.SetInstalledAsync("journal", true);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.SetInstalledAsync("health", true));
    }

    private static async Task InitializeDatabaseAsync(string databasePath)
    {
        SomniaDatabaseInitializer initializer = new(
            SomniaDatabase.CreateFactory(databasePath),
            new SomniaBackupService(databasePath));
        await initializer.InitializeAsync();
    }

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
