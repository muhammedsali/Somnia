using System.IO;
using FluentFlyoutWPF.Somnia.Data;
using FluentFlyoutWPF.Somnia.ViewModels;
using Microsoft.Data.Sqlite;
using Xunit;

namespace FluentFlyout.Tests.Somnia;

[Collection("Somnia backup database")]
public sealed class LocalDataViewModelTests
{
    [Fact]
    public async Task RestoreBackupAsync_ShowsUnsupportedBackupFailureWithoutThrowing()
    {
        string directory = Path.Combine(Environment.CurrentDirectory, ".somnia-test-data", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        string databasePath = Path.Combine(directory, "somnia.db");
        string backupPath = Path.Combine(directory, "unsupported.db");
        try
        {
            using (SqliteConnection database = new(new SqliteConnectionStringBuilder
            {
                DataSource = databasePath,
                Mode = SqliteOpenMode.ReadWriteCreate
            }.ToString()))
            {
                database.Open();
            }

            using (SqliteConnection backup = new(new SqliteConnectionStringBuilder
            {
                DataSource = backupPath,
                Mode = SqliteOpenMode.ReadWriteCreate
            }.ToString()))
            {
                backup.Open();
                await using SqliteCommand command = backup.CreateCommand();
                command.CommandText = "PRAGMA user_version = 999;";
                await command.ExecuteNonQueryAsync();
            }

            SqliteConnection.ClearAllPools();
            LocalDataViewModel viewModel = new(
                new SomniaBackupService(databasePath),
                key => key);

            await viewModel.RestoreBackupAsync(backupPath);

            Assert.Contains("SomniaLocalDataOperationFailed", viewModel.StatusMessage);
            Assert.False(viewModel.IsBusy);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }
}
