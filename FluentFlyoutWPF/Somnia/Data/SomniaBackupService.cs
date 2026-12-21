using System.Globalization;
using System.IO;
using Microsoft.Data.Sqlite;

namespace FluentFlyoutWPF.Somnia.Data;

public sealed class SomniaBackupService(string databasePath)
{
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
        await Task.Run(() =>
        {
            using SqliteConnection source = new(new SqliteConnectionStringBuilder
            {
                DataSource = Path.GetFullPath(databasePath),
                Mode = SqliteOpenMode.ReadWrite
            }.ToString());
            using SqliteConnection destination = new(new SqliteConnectionStringBuilder
            {
                DataSource = backupPath
            }.ToString());
            source.Open();
            destination.Open();
            source.BackupDatabase(destination);
        }, cancellationToken).ConfigureAwait(false);
        return backupPath;
    }
}
