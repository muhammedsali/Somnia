using System.IO;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Data;
using FluentFlyoutWPF.Somnia.Services;
using FluentFlyoutWPF.Somnia.ViewModels;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FluentFlyout.Tests.Somnia;

public sealed class ModuleCatalogViewModelTests
{
    [Fact]
    public async Task InstallCommandIsDisabledWhenOrbitIsFull()
    {
        using DatabaseWorkspace workspace = new();
        await InitializeDatabaseAsync(workspace.DatabasePath);
        OrbitService service = new(SomniaDatabase.CreateFactory(workspace.DatabasePath));

        await service.SetInstalledAsync("notes", false);
        foreach (string moduleId in new[] { "focus", "habits", "journal", "health" })
        {
            await service.SetInstalledAsync(moduleId, true);
        }

        ModuleCatalogViewModel viewModel = new(service);
        await viewModel.LoadAsync();

        Assert.Equal(SomniaDefaults.MaxOrbitSlots, (await service.GetOrbitAsync()).UsedSlots);
        Assert.True(viewModel.IsOrbitFull);
        OrbitCatalogItem notes = viewModel.Modules.Single(module => module.Id == "notes");
        Assert.True(notes.IsAvailable);
        Assert.False(notes.IsInstalled);
        Assert.False(viewModel.InstallModuleCommand.CanExecute("notes"));
    }

    [Fact]
    public async Task InstallCommandRefreshesAndHandlesCapacityReachedSinceCatalogLoad()
    {
        using DatabaseWorkspace workspace = new();
        await InitializeDatabaseAsync(workspace.DatabasePath);
        OrbitService service = new(SomniaDatabase.CreateFactory(workspace.DatabasePath));

        await service.SetInstalledAsync("notes", false);
        foreach (string moduleId in new[] { "focus", "habits", "journal" })
        {
            await service.SetInstalledAsync(moduleId, true);
        }

        ModuleCatalogViewModel viewModel = new(service);
        await viewModel.LoadAsync();
        Assert.True(viewModel.InstallModuleCommand.CanExecute("notes"));

        await service.SetInstalledAsync("health", true);

        await viewModel.InstallModuleCommand.ExecuteAsync("notes");

        Assert.Equal(SomniaDefaults.MaxOrbitSlots, (await service.GetOrbitAsync()).UsedSlots);
        Assert.True(viewModel.IsOrbitFull);
        Assert.False(viewModel.InstallModuleCommand.CanExecute("notes"));
        using SomniaDbContext reopenedContext =
            SomniaDatabase.CreateFactory(workspace.DatabasePath).CreateDbContext();
        Assert.False((await reopenedContext.OrbitModules.SingleAsync(module => module.Id == "notes")).IsInstalled);
    }

    [Fact]
    public async Task AvailableModuleCanBeReinstalledFromCatalogWhileFutureModulesStayUnavailable()
    {
        using DatabaseWorkspace workspace = new();
        await InitializeDatabaseAsync(workspace.DatabasePath);
        OrbitService service = new(SomniaDatabase.CreateFactory(workspace.DatabasePath));
        ModuleCatalogViewModel viewModel = new(service);
        await viewModel.LoadAsync();

        await service.SetInstalledAsync("notes", false);
        await viewModel.LoadAsync();

        OrbitCatalogItem notes = viewModel.Modules.Single(module => module.Id == "notes");
        OrbitCatalogItem focus = viewModel.Modules.Single(module => module.Id == "focus");
        Assert.True(notes.IsAvailable);
        Assert.False(notes.IsInstalled);
        Assert.True(viewModel.InstallModuleCommand.CanExecute("notes"));
        Assert.False(focus.IsAvailable);
        Assert.False(viewModel.InstallModuleCommand.CanExecute("focus"));

        await viewModel.InstallModuleCommand.ExecuteAsync("focus");
        await viewModel.InstallModuleCommand.ExecuteAsync("notes");

        using SomniaDbContext reopenedContext =
            SomniaDatabase.CreateFactory(workspace.DatabasePath).CreateDbContext();
        var reinstalledNotes = await reopenedContext.OrbitModules.SingleAsync(module => module.Id == "notes");
        var unavailableFocus = await reopenedContext.OrbitModules.SingleAsync(module => module.Id == "focus");
        Assert.True(reinstalledNotes.IsInstalled);
        Assert.Equal(0, reinstalledNotes.OrbitSlot);
        Assert.False(unavailableFocus.IsInstalled);
        Assert.Null(unavailableFocus.OrbitSlot);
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
