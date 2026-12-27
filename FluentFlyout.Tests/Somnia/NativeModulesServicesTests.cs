using System.IO;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Data;
using FluentFlyoutWPF.Somnia.Services;
using Microsoft.Data.Sqlite;
using Xunit;

namespace FluentFlyout.Tests.Somnia;

// FocusService, HabitsService ve QuickLinksService yeni yerli modül birim testleri.
// Unit tests for the new native modules: FocusService, HabitsService, and QuickLinksService.
public sealed class NativeModulesServicesTests
{
    [Fact]
    public async Task FocusService_RecordsSessionsAndComputesTodayAndWeeklyTotals()
    {
        using DatabaseWorkspace workspace = new();
        FocusService service = new(workspace.CreateFactory());
        DateOnly today = DateOnly.FromDateTime(DateTime.Now);

        int sessionId = await service.RecordSessionAsync(new FocusSessionDraft("Derin Çalışma", 25, "Focus"));
        await service.RecordSessionAsync(new FocusSessionDraft("Kısa Mola", 5, "ShortBreak"));

        FocusOverview overview = await service.GetOverviewAsync(today);

        Assert.Equal(25, overview.TodayMinutes);
        Assert.Equal(1, overview.TodaySessionCount);
        Assert.Equal(25, overview.WeeklyMinutes);
        Assert.Equal(2, overview.RecentSessions.Count);

        await service.DeleteSessionAsync(sessionId);
        FocusOverview afterDelete = await service.GetOverviewAsync(today);
        Assert.Equal(0, afterDelete.TodayMinutes);
    }

    [Fact]
    public async Task HabitsService_TracksDailyToggleAndConsecutiveStreaks()
    {
        using DatabaseWorkspace workspace = new();
        HabitsService service = new(workspace.CreateFactory());
        DateOnly today = new(2026, 12, 27);

        int habitId = await service.CreateHabitAsync(new HabitDraft("Kitap Oku", "Günde 20 sayfa", "Gelişim"));
        await service.ToggleCompletionAsync(habitId, today.AddDays(-1));
        await service.ToggleCompletionAsync(habitId, today);

        HabitsOverview overview = await service.GetOverviewAsync(today);
        HabitSummary habit = Assert.Single(overview.Habits);

        Assert.Equal(1, overview.TotalHabits);
        Assert.Equal(1, overview.CompletedToday);
        Assert.True(habit.IsCompletedToday);
        Assert.Equal(2, habit.CurrentStreak);
        Assert.Equal(7, habit.LastSevenDays.Count);

        await service.ToggleCompletionAsync(habitId, today);
        HabitsOverview toggledOff = await service.GetOverviewAsync(today);
        Assert.False(Assert.Single(toggledOff.Habits).IsCompletedToday);
        Assert.Equal(1, Assert.Single(toggledOff.Habits).CurrentStreak);
    }

    [Fact]
    public async Task QuickLinksService_ValidatesTargetsAndPersistsShortcuts()
    {
        using DatabaseWorkspace workspace = new();
        QuickLinksService service = new(workspace.CreateFactory());

        int id = await service.CreateAsync(new QuickLinkDraft("GitHub Somnia", "https://github.com/muhammedsali/Somnia", "Geliştirme", "Globe"));

        IReadOnlyList<QuickLinkSummary> all = await service.GetAllAsync();
        QuickLinkSummary saved = Assert.Single(all);
        Assert.Equal(id, saved.Id);
        Assert.Equal("GitHub Somnia", saved.Title);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.CreateAsync(new QuickLinkDraft("Geçersiz", "javascript:alert(1)")));

        await service.DeleteAsync(id);
        Assert.Empty(await service.GetAllAsync());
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
            new SomniaDatabaseInitializer(
                    SomniaDatabase.CreateFactory(DatabasePath),
                    new SomniaBackupService(DatabasePath))
                .InitializeAsync()
                .GetAwaiter()
                .GetResult();
        }

        private string DirectoryPath { get; }

        private string DatabasePath { get; }

        public Microsoft.EntityFrameworkCore.IDbContextFactory<SomniaDbContext> CreateFactory() =>
            SomniaDatabase.CreateFactory(DatabasePath);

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
