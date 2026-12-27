using System.Globalization;
using System.IO;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FluentFlyoutWPF.Somnia.Data;

public sealed class SomniaBackupService(string databasePath)
{
    private const int BackupSchemaVersion = 1;
    private static readonly string[] RequiredTables =
    [
        "__EFMigrationsHistory",
        "OrbitModules",
        "NoteFolders",
        "Notes",
        "NoteChecklistItems",
        "BudgetCategories",
        "FinanceTransactions",
        "WaterDayGoals",
        "WaterIntakes",
        "Tasks",
        "CalendarEvents",
        "SomniaPreferences",
        "FocusSessions",
        "Habits",
        "HabitLogs",
        "QuickLinks"
    ];

    public async Task<string> CreateSafetyCopyAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!File.Exists(databasePath))
        {
            throw new FileNotFoundException("The Somnia database does not exist.", databasePath);
        }

        string directory = Path.GetDirectoryName(Path.GetFullPath(databasePath))!;
        string timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmssfff", CultureInfo.InvariantCulture);
        string backupPath = Path.Combine(directory, $"{Path.GetFileName(databasePath)}.{timestamp}.{Guid.NewGuid():N}.bak");
        await CopyDatabaseAsync(databasePath, backupPath, cancellationToken).ConfigureAwait(false);
        return backupPath;
    }

    public async Task CreateBackupAsync(string destinationPath, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        EnsureDifferentPaths(databasePath, destinationPath);
        EnsureDatabaseExists(databasePath);
        string fullDestinationPath = Path.GetFullPath(destinationPath);
        string? destinationDirectory = Path.GetDirectoryName(fullDestinationPath);
        if (string.IsNullOrEmpty(destinationDirectory) || !Directory.Exists(destinationDirectory))
        {
            throw new DirectoryNotFoundException("The selected backup folder does not exist.");
        }

        await Task.Run(() =>
        {
            using SqliteConnection source = OpenConnection(databasePath, SqliteOpenMode.ReadWrite);
            using SqliteConnection destination = OpenConnection(fullDestinationPath, SqliteOpenMode.ReadWriteCreate);
            source.BackupDatabase(destination);
            ExecuteNonQuery(destination, $"PRAGMA user_version = {BackupSchemaVersion};");
        }, cancellationToken).ConfigureAwait(false);
    }

    public async Task RestoreBackupAsync(string sourcePath, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        EnsureDifferentPaths(databasePath, sourcePath);
        EnsureDatabaseExists(databasePath);
        if (!File.Exists(sourcePath))
        {
            throw new FileNotFoundException("The selected Somnia backup does not exist.", sourcePath);
        }

        string fullSourcePath = Path.GetFullPath(sourcePath);
        await Task.Run(() => ValidateBackup(fullSourcePath), cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();

        string fullDatabasePath = Path.GetFullPath(databasePath);
        string databaseDirectory = Path.GetDirectoryName(fullDatabasePath)!;
        string stagingPath = Path.Combine(databaseDirectory, $"{Path.GetFileName(databasePath)}.{Guid.NewGuid():N}.restore");
        try
        {
            await Task.Run(() =>
            {
                using SqliteConnection source = OpenConnection(fullSourcePath, SqliteOpenMode.ReadOnly);
                using SqliteConnection destination = OpenConnection(stagingPath, SqliteOpenMode.ReadWriteCreate);
                source.BackupDatabase(destination);
                ExecuteNonQuery(destination, $"PRAGMA user_version = {BackupSchemaVersion};");
            }, cancellationToken).ConfigureAwait(false);
            await Task.Run(() => ValidateBackup(stagingPath), cancellationToken).ConfigureAwait(false);

            await CreateSafetyCopyAsync(cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            SqliteConnection.ClearAllPools();
            await Task.Run(() => File.Replace(stagingPath, fullDatabasePath, null), cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            if (File.Exists(stagingPath))
            {
                File.Delete(stagingPath);
            }
        }
    }

    private static void ValidateBackup(string backupPath)
    {
        using SqliteConnection backup = OpenConnection(backupPath, SqliteOpenMode.ReadOnly);
        int schemaVersion = Convert.ToInt32(ExecuteScalar(backup, "PRAGMA user_version;"));
        if (schemaVersion != BackupSchemaVersion)
        {
            throw new InvalidDataException($"The Somnia backup schema version {schemaVersion} is not supported.");
        }

        using (SqliteCommand integrityCheck = backup.CreateCommand())
        {
            integrityCheck.CommandText = "PRAGMA integrity_check;";
            using SqliteDataReader results = integrityCheck.ExecuteReader();
            bool hasResult = false;
            while (results.Read())
            {
                hasResult = true;
                if (!string.Equals(results.GetString(0), "ok", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidDataException("The selected Somnia backup failed its integrity check.");
                }
            }

            if (!hasResult)
            {
                throw new InvalidDataException("The selected Somnia backup did not return an integrity result.");
            }
        }

        HashSet<string> existingTables = new(StringComparer.OrdinalIgnoreCase);
        using (SqliteCommand tableQuery = backup.CreateCommand())
        {
            tableQuery.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table';";
            using SqliteDataReader tables = tableQuery.ExecuteReader();
            while (tables.Read())
            {
                existingTables.Add(tables.GetString(0));
            }
        }

        string[] missingTables = RequiredTables.Where(table => !existingTables.Contains(table)).ToArray();
        if (missingTables.Length > 0)
        {
            throw new InvalidDataException("The selected file is not a supported Somnia database backup.");
        }

        ValidateSomniaSchema(backup);
    }

    private static void ValidateSomniaSchema(SqliteConnection backup)
    {
        DbContextOptions<SomniaDbContext> options = new DbContextOptionsBuilder<SomniaDbContext>()
            .UseSqlite(backup)
            .Options;
        using SomniaDbContext context = new(options);

        string[] knownMigrations = context.Database.GetMigrations()
            .OrderBy(migration => migration, StringComparer.Ordinal)
            .ToArray();
        string[] appliedMigrations = context.Database.GetAppliedMigrations()
            .OrderBy(migration => migration, StringComparer.Ordinal)
            .ToArray();
        if (!knownMigrations.SequenceEqual(appliedMigrations, StringComparer.Ordinal))
        {
            throw new InvalidDataException("The selected Somnia backup does not match a supported database schema.");
        }

        context.Database.OpenConnection();
        foreach (var table in context.Model.GetRelationalModel().Tables)
        {
            HashSet<string> expectedColumns = table.Columns
                .Select(column => column.Name)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            HashSet<string> actualColumns = new(StringComparer.OrdinalIgnoreCase);
            using SqliteCommand tableQuery = backup.CreateCommand();
            tableQuery.CommandText = $"PRAGMA table_info(\"{table.Name.Replace("\"", "\"\"")}\");";
            using SqliteDataReader columns = tableQuery.ExecuteReader();
            while (columns.Read())
            {
                actualColumns.Add(columns.GetString(1));
            }

            if (!expectedColumns.SetEquals(actualColumns))
            {
                throw new InvalidDataException($"The Somnia backup table '{table.Name}' does not match the supported schema.");
            }
        }
    }

    private static async Task CopyDatabaseAsync(
        string sourcePath,
        string destinationPath,
        CancellationToken cancellationToken)
    {
        await Task.Run(() =>
        {
            using SqliteConnection source = OpenConnection(sourcePath, SqliteOpenMode.ReadWrite);
            using SqliteConnection destination = OpenConnection(destinationPath, SqliteOpenMode.ReadWriteCreate);
            source.BackupDatabase(destination);
        }, cancellationToken).ConfigureAwait(false);
    }

    private static SqliteConnection OpenConnection(string path, SqliteOpenMode mode)
    {
        SqliteConnection connection = new(new SqliteConnectionStringBuilder
        {
            DataSource = Path.GetFullPath(path),
            Mode = mode
        }.ToString());
        connection.Open();
        return connection;
    }

    private static object? ExecuteScalar(SqliteConnection connection, string sql)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteScalar();
    }

    private static void ExecuteNonQuery(SqliteConnection connection, string sql)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private static void EnsureDatabaseExists(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("The Somnia database does not exist.", path);
        }
    }

    private static void EnsureDifferentPaths(string firstPath, string secondPath)
    {
        if (string.Equals(
                Path.GetFullPath(firstPath),
                Path.GetFullPath(secondPath),
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("The Somnia database cannot be used as its own backup.", nameof(secondPath));
        }
    }
}
