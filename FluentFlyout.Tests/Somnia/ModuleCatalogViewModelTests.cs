using System.IO;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Data;
using FluentFlyoutWPF.Somnia.Services;
using FluentFlyoutWPF.Somnia.ViewModels;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FluentFlyout.Tests.Somnia;

// Modül Kataloğu kurulum, kaldırma, açma ve filtreleme testleri.
// Tests for Module Catalog install, uninstall, open navigation, and filtering.
public sealed class ModuleCatalogViewModelTests
{
    [Fact]
    public async Task InstallAndUninstall_PersistsToSqliteAndUpdatesCatalogState()
    {
        using DatabaseWorkspace workspace = new();
        await InitializeDatabaseAsync(workspace.DatabasePath);
        OrbitService service = new(SomniaDatabase.CreateFactory(workspace.DatabasePath));
        ModuleCatalogViewModel viewModel = new(service);

        await viewModel.LoadAsync();
        Assert.Equal(8, viewModel.TotalCount);
        Assert.Equal(5, viewModel.InstalledCount);
        Assert.All(viewModel.Modules, module => Assert.True(module.IsAvailable));

        // Yeni bir yerli modül (focus) kur. // Install a new native module (focus).
        Assert.True(viewModel.InstallModuleCommand.CanExecute("focus"));
        await viewModel.InstallModuleCommand.ExecuteAsync("focus");

        Assert.Equal(6, viewModel.InstalledCount);
        Assert.True(viewModel.UninstallModuleCommand.CanExecute("focus"));
        Assert.True(viewModel.OpenModuleCommand.CanExecute("focus"));

        // Aç butonuna basıldığında hedef sayfayı tetikle. // Verify Open command raises navigation request.
        SomniaPageKey? navigatedPage = null;
        viewModel.NavigationRequested += page => navigatedPage = page;
        viewModel.OpenModuleCommand.Execute("focus");
        Assert.Equal(SomniaPageKey.Focus, navigatedPage);

        // Kaldır butonuna basıldığında SQLite'tan devre dışı bırak. // Verify Uninstall persists in SQLite.
        await viewModel.UninstallModuleCommand.ExecuteAsync("notes");
        Assert.Equal(5, viewModel.InstalledCount);

        using SomniaDbContext reopened = SomniaDatabase.CreateFactory(workspace.DatabasePath).CreateDbContext();
        var notesEntity = await reopened.OrbitModules.SingleAsync(module => module.Id == "notes");
        var focusEntity = await reopened.OrbitModules.SingleAsync(module => module.Id == "focus");
        Assert.False(notesEntity.IsInstalled);
        Assert.Null(notesEntity.OrbitSlot);
        Assert.True(focusEntity.IsInstalled);
        Assert.NotNull(focusEntity.OrbitSlot);
    }

    [Fact]
    public async Task FilterAndSearch_NarrowCatalogModulesAccurately()
    {
        using DatabaseWorkspace workspace = new();
        await InitializeDatabaseAsync(workspace.DatabasePath);
        OrbitService service = new(SomniaDatabase.CreateFactory(workspace.DatabasePath));
        ModuleCatalogViewModel viewModel = new(service);
        await viewModel.LoadAsync();

        viewModel.SelectFilterCommand.Execute("Kullanılabilir");
        Assert.Equal(3, viewModel.FilteredModules.Count);
        Assert.All(viewModel.FilteredModules, item => Assert.False(item.IsInstalled));

        viewModel.SelectFilterCommand.Execute("Tümü");
        viewModel.SearchText = "Pomodoro";
        OrbitCatalogItem match = Assert.Single(viewModel.FilteredModules);
        Assert.Equal("focus", match.Id);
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
