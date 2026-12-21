using System.IO;
using FluentFlyoutWPF.Somnia.Data;
using FluentFlyoutWPF.Somnia.Data.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FluentFlyout.Tests.Somnia;

[CollectionDefinition("Somnia backup database", DisableParallelization = true)]
public sealed class SomniaBackupDatabaseCollection
{
}

[Collection("Somnia backup database")]
public sealed class SomniaBackupServiceTests
{
    [Fact]
    public async Task CreateBackupAsync_CreatesVersionedReadableBackup()
    {
        using DatabaseWorkspace workspace = new();
        await InitializeDatabaseAsync(workspace.DatabasePath);
        await AddPreferenceAsync(workspace.DatabasePath, "backup-marker", "present");
        string backupPath = Path.Combine(workspace.DirectoryPath, "somnia-export.db");

        await new SomniaBackupService(workspace.DatabasePath).CreateBackupAsync(backupPath);

        Assert.True(File.Exists(backupPath));
        using SqliteConnection backup = OpenDatabase(backupPath, readOnly: true);
        Assert.Equal(1, await ReadIntAsync(backup, "PRAGMA user_version;"));
        Assert.Equal("ok", await ReadStringAsync(backup, "PRAGMA integrity_check;"));
        Assert.Equal(
            "present",
            await ReadStringAsync(backup, "SELECT Value FROM SomniaPreferences WHERE Key = 'backup-marker';"));
    }

    [Fact]
    public async Task RestoreBackupAsync_RestoresAllModuleRecords()
    {
        using DatabaseWorkspace workspace = new();
        await InitializeDatabaseAsync(workspace.DatabasePath);
        await InitializeDatabaseAsync(workspace.SourceDatabasePath);
        await AddAllModuleRecordsAsync(workspace.SourceDatabasePath);
        await AddPreferenceAsync(workspace.DatabasePath, "live-only", "preserved-until-restore");
        string backupPath = Path.Combine(workspace.DirectoryPath, "source-backup.db");
        await new SomniaBackupService(workspace.SourceDatabasePath).CreateBackupAsync(backupPath);
        SqliteConnection.ClearAllPools();

        await new SomniaBackupService(workspace.DatabasePath).RestoreBackupAsync(backupPath);

        IDbContextFactory<SomniaDbContext> restoredFactory = SomniaDatabase.CreateFactory(workspace.DatabasePath);
        await using SomniaDbContext restored = await restoredFactory.CreateDbContextAsync();
        Assert.Contains(await restored.OrbitModules.ToListAsync(), module => module.Id == "backup-module");
        Assert.Equal("Imported folder", await restored.NoteFolders.Select(folder => folder.Name).SingleAsync());
        Assert.Equal("Imported note", await restored.Notes.Select(note => note.Title).SingleAsync());
        Assert.Equal("Checklist entry", await restored.NoteChecklistItems.Select(item => item.Text).SingleAsync());
        Assert.Equal("Imported category", await restored.BudgetCategories
            .Where(category => category.Name == "Imported category")
            .Select(category => category.Name)
            .SingleAsync());
        Assert.Equal("Imported transaction", await restored.FinanceTransactions.Select(item => item.Title).SingleAsync());
        Assert.Equal(1, await restored.WaterDayGoals.CountAsync());
        Assert.Equal("Imported intake", await restored.WaterIntakes.Select(item => item.Label).SingleAsync());
        Assert.Equal("Imported task", await restored.Tasks.Select(item => item.Title).SingleAsync());
        Assert.Equal("Imported event", await restored.CalendarEvents.Select(item => item.Title).SingleAsync());
        Assert.Equal("restored", await restored.SomniaPreferences
            .Where(preference => preference.Key == "backup-marker")
            .Select(preference => preference.Value)
            .SingleAsync());
        Assert.False(await restored.SomniaPreferences.AnyAsync(preference => preference.Key == "live-only"));
    }

    [Fact]
    public async Task RestoreBackupAsync_RejectsInvalidFileWithoutReplacingDatabase()
    {
        using DatabaseWorkspace workspace = new();
        await InitializeDatabaseAsync(workspace.DatabasePath);
        await AddPreferenceAsync(workspace.DatabasePath, "live-marker", "unchanged");
        string invalidBackupPath = Path.Combine(workspace.DirectoryPath, "invalid.db");
        await File.WriteAllTextAsync(invalidBackupPath, "not a SQLite database");
        SqliteConnection.ClearAllPools();

        await Assert.ThrowsAnyAsync<Exception>(() =>
            new SomniaBackupService(workspace.DatabasePath).RestoreBackupAsync(invalidBackupPath));

        IDbContextFactory<SomniaDbContext> factory = SomniaDatabase.CreateFactory(workspace.DatabasePath);
        await using SomniaDbContext context = await factory.CreateDbContextAsync();
        Assert.Equal("unchanged", await context.SomniaPreferences
            .Where(preference => preference.Key == "live-marker")
            .Select(preference => preference.Value)
            .SingleAsync());
        Assert.Empty(Directory.GetFiles(workspace.DirectoryPath, "somnia.db.*.bak"));
    }

    [Fact]
    public async Task RestoreBackupAsync_RejectsUnsupportedSchemaVersion()
    {
        using DatabaseWorkspace workspace = new();
        await InitializeDatabaseAsync(workspace.DatabasePath);
        await InitializeDatabaseAsync(workspace.SourceDatabasePath);
        await AddPreferenceAsync(workspace.DatabasePath, "live-marker", "unchanged");
        await AddPreferenceAsync(workspace.SourceDatabasePath, "source-marker", "not-restored");
        string backupPath = Path.Combine(workspace.DirectoryPath, "unsupported.db");
        await new SomniaBackupService(workspace.SourceDatabasePath).CreateBackupAsync(backupPath);
        SqliteConnection.ClearAllPools();
        using (SqliteConnection connection = OpenDatabase(backupPath))
        {
            await ExecuteAsync(connection, "PRAGMA user_version = 999;");
        }
        SqliteConnection.ClearAllPools();

        await Assert.ThrowsAnyAsync<Exception>(() =>
            new SomniaBackupService(workspace.DatabasePath).RestoreBackupAsync(backupPath));

        IDbContextFactory<SomniaDbContext> factory = SomniaDatabase.CreateFactory(workspace.DatabasePath);
        await using SomniaDbContext context = await factory.CreateDbContextAsync();
        Assert.Equal("unchanged", await context.SomniaPreferences
            .Where(preference => preference.Key == "live-marker")
            .Select(preference => preference.Value)
            .SingleAsync());
        Assert.Empty(Directory.GetFiles(workspace.DirectoryPath, "somnia.db.*.bak"));
    }

    [Fact]
    public async Task RestoreBackupAsync_RejectsIncompatibleTableSchema()
    {
        using DatabaseWorkspace workspace = new();
        await InitializeDatabaseAsync(workspace.DatabasePath);
        await InitializeDatabaseAsync(workspace.SourceDatabasePath);
        await AddPreferenceAsync(workspace.DatabasePath, "live-marker", "unchanged");
        string backupPath = Path.Combine(workspace.DirectoryPath, "incompatible.db");
        await new SomniaBackupService(workspace.SourceDatabasePath).CreateBackupAsync(backupPath);
        SqliteConnection.ClearAllPools();
        using (SqliteConnection backup = OpenDatabase(backupPath))
        {
            await ExecuteAsync(backup, "ALTER TABLE SomniaPreferences RENAME COLUMN Value TO RenamedValue;");
        }
        SqliteConnection.ClearAllPools();

        await Assert.ThrowsAsync<InvalidDataException>(() =>
            new SomniaBackupService(workspace.DatabasePath).RestoreBackupAsync(backupPath));

        IDbContextFactory<SomniaDbContext> factory = SomniaDatabase.CreateFactory(workspace.DatabasePath);
        await using SomniaDbContext context = await factory.CreateDbContextAsync();
        Assert.Equal("unchanged", await context.SomniaPreferences
            .Where(preference => preference.Key == "live-marker")
            .Select(preference => preference.Value)
            .SingleAsync());
        Assert.Empty(Directory.GetFiles(workspace.DirectoryPath, "somnia.db.*.bak"));
    }

    [Fact]
    public async Task RestoreBackupAsync_LeavesLiveDatabaseUntouchedWhenAtomicReplacementIsBlocked()
    {
        using DatabaseWorkspace workspace = new();
        await InitializeDatabaseAsync(workspace.DatabasePath);
        await InitializeDatabaseAsync(workspace.SourceDatabasePath);
        await AddPreferenceAsync(workspace.DatabasePath, "live-marker", "unchanged");
        await AddPreferenceAsync(workspace.SourceDatabasePath, "source-marker", "restored");
        string backupPath = Path.Combine(workspace.DirectoryPath, "replacement-source.db");
        await new SomniaBackupService(workspace.SourceDatabasePath).CreateBackupAsync(backupPath);
        SqliteConnection.ClearAllPools();

        using (FileStream heldOpen = new(workspace.DatabasePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        {
            await Assert.ThrowsAnyAsync<IOException>(() =>
                new SomniaBackupService(workspace.DatabasePath).RestoreBackupAsync(backupPath));
        }

        SqliteConnection.ClearAllPools();
        IDbContextFactory<SomniaDbContext> factory = SomniaDatabase.CreateFactory(workspace.DatabasePath);
        await using SomniaDbContext context = await factory.CreateDbContextAsync();
        Assert.Equal("unchanged", await context.SomniaPreferences
            .Where(preference => preference.Key == "live-marker")
            .Select(preference => preference.Value)
            .SingleAsync());
        Assert.False(await context.SomniaPreferences.AnyAsync(preference => preference.Key == "source-marker"));
    }

    [Fact]
    public async Task RestoreBackupAsync_CreatesSafetyCopyBeforeReplacement()
    {
        using DatabaseWorkspace workspace = new();
        await InitializeDatabaseAsync(workspace.DatabasePath);
        await InitializeDatabaseAsync(workspace.SourceDatabasePath);
        await AddPreferenceAsync(workspace.DatabasePath, "live-marker", "before-restore");
        await AddPreferenceAsync(workspace.SourceDatabasePath, "source-marker", "restored");
        string backupPath = Path.Combine(workspace.DirectoryPath, "source-export.db");
        await new SomniaBackupService(workspace.SourceDatabasePath).CreateBackupAsync(backupPath);
        SqliteConnection.ClearAllPools();

        await new SomniaBackupService(workspace.DatabasePath).RestoreBackupAsync(backupPath);

        string safetyCopyPath = Assert.Single(Directory.GetFiles(workspace.DirectoryPath, "somnia.db.*.bak"));
        using SqliteConnection safetyCopy = OpenDatabase(safetyCopyPath, readOnly: true);
        Assert.Equal(
            "before-restore",
            await ReadStringAsync(safetyCopy, "SELECT Value FROM SomniaPreferences WHERE Key = 'live-marker';"));
        IDbContextFactory<SomniaDbContext> factory = SomniaDatabase.CreateFactory(workspace.DatabasePath);
        await using SomniaDbContext restored = await factory.CreateDbContextAsync();
        Assert.Equal("restored", await restored.SomniaPreferences
            .Where(preference => preference.Key == "source-marker")
            .Select(preference => preference.Value)
            .SingleAsync());
    }

    private static async Task InitializeDatabaseAsync(string databasePath) =>
        await new SomniaDatabaseInitializer(
            SomniaDatabase.CreateFactory(databasePath),
            new SomniaBackupService(databasePath)).InitializeAsync();

    private static async Task AddPreferenceAsync(string databasePath, string key, string value)
    {
        IDbContextFactory<SomniaDbContext> factory = SomniaDatabase.CreateFactory(databasePath);
        await using SomniaDbContext context = await factory.CreateDbContextAsync();
        context.SomniaPreferences.Add(new SomniaPreferenceEntity { Key = key, Value = value });
        await context.SaveChangesAsync();
    }

    private static async Task AddAllModuleRecordsAsync(string databasePath)
    {
        IDbContextFactory<SomniaDbContext> factory = SomniaDatabase.CreateFactory(databasePath);
        await using SomniaDbContext context = await factory.CreateDbContextAsync();
        NoteFolderEntity folder = new() { Name = "Imported folder" };
        NoteEntity note = new()
        {
            Folder = folder,
            Title = "Imported note",
            Content = "Body",
            Tag = "backup",
            Color = "blue"
        };
        note.ChecklistItems.Add(new NoteChecklistItemEntity { Text = "Checklist entry" });
        BudgetCategoryEntity category = new() { Name = "Imported category" };
        context.OrbitModules.Add(new OrbitModuleEntity
        {
            Id = "backup-module",
            Name = "Backup module",
            Description = "A module saved in the backup",
            Icon = "Database"
        });
        context.NoteFolders.Add(folder);
        context.Notes.Add(note);
        context.BudgetCategories.Add(category);
        context.FinanceTransactions.Add(new FinanceTransactionEntity
        {
            BudgetCategory = category,
            Amount = 12.5m,
            Title = "Imported transaction"
        });
        context.WaterDayGoals.Add(new WaterDayGoalEntity
        {
            LocalDate = new DateOnly(2026, 12, 21),
            TargetMl = 2400
        });
        context.WaterIntakes.Add(new WaterIntakeEntity { Label = "Imported intake", AmountMl = 250 });
        context.Tasks.Add(new SomniaTaskEntity { Title = "Imported task", Category = "Personal" });
        context.CalendarEvents.Add(new CalendarEventEntity
        {
            Title = "Imported event",
            EventType = "Meeting",
            Location = "Home"
        });
        context.SomniaPreferences.Add(new SomniaPreferenceEntity
        {
            Key = "backup-marker",
            Value = "restored"
        });
        await context.SaveChangesAsync();
    }

    private static SqliteConnection OpenDatabase(string path, bool readOnly = false)
    {
        SqliteConnection connection = new(new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = readOnly ? SqliteOpenMode.ReadOnly : SqliteOpenMode.ReadWrite
        }.ToString());
        connection.Open();
        return connection;
    }

    private static async Task<int> ReadIntAsync(SqliteConnection connection, string sql)
    {
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }

    private static async Task<string> ReadStringAsync(SqliteConnection connection, string sql)
    {
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToString(await command.ExecuteScalarAsync())!;
    }

    private static async Task ExecuteAsync(SqliteConnection connection, string sql)
    {
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    private sealed class DatabaseWorkspace : IDisposable
    {
        public DatabaseWorkspace()
        {
            DirectoryPath = Path.Combine(Environment.CurrentDirectory, ".somnia-test-data", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(DirectoryPath);
            DatabasePath = Path.Combine(DirectoryPath, "somnia.db");
            SourceDatabasePath = Path.Combine(DirectoryPath, "source.db");
        }

        public string DirectoryPath { get; }

        public string DatabasePath { get; }

        public string SourceDatabasePath { get; }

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
