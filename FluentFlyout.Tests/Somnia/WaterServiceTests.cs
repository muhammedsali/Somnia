using System.IO;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Data;
using FluentFlyoutWPF.Somnia.Data.Entities;
using FluentFlyoutWPF.Somnia.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FluentFlyout.Tests.Somnia;

public sealed class WaterServiceTests
{
    [Fact]
    public async Task AddIntakeAsync_PersistsTimestampAndAmount()
    {
        using DatabaseWorkspace workspace = new();
        WaterService service = workspace.CreateService();
        DateTimeOffset occurredAt = LocalTime(new DateOnly(2026, 12, 21), new TimeOnly(13, 45));

        Guid intakeId = await service.AddIntakeAsync(375, "Bottle", occurredAt);

        using SomniaDbContext context = workspace.CreateFactory().CreateDbContext();
        WaterIntakeEntity intake = await context.WaterIntakes.SingleAsync();
        Assert.Equal(375, intake.AmountMl);
        Assert.Equal("Bottle", intake.Label);
        Assert.Equal(occurredAt.UtcDateTime, intake.RecordedAt);
        WaterIntakeOverview overviewIntake = Assert.Single(
            (await service.GetOverviewAsync(new DateOnly(2026, 12, 21))).Intakes);
        Assert.Equal(intakeId, overviewIntake.Id);
        Assert.Equal(occurredAt, overviewIntake.RecordedAt);
    }

    [Fact]
    public async Task AddIntakeAsync_RejectsNonPositiveAmount()
    {
        using DatabaseWorkspace workspace = new();
        WaterService service = workspace.CreateService();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.AddIntakeAsync(
            0,
            "Invalid",
            LocalTime(new DateOnly(2026, 12, 21), new TimeOnly(13, 45))));

        using SomniaDbContext context = workspace.CreateFactory().CreateDbContext();
        Assert.Empty(await context.WaterIntakes.ToArrayAsync());
    }

    [Fact]
    public async Task GetOverviewAsync_UsesGoalForRequestedDate()
    {
        using DatabaseWorkspace workspace = new();
        WaterService service = workspace.CreateService();
        DateOnly date = new(2026, 12, 20);
        await service.SetDailyGoalAsync(date, 2200);

        WaterOverview overview = await service.GetOverviewAsync(date);

        Assert.Equal(2200, overview.TargetMl);
        Assert.Equal(0, overview.TotalMl);
        Assert.Equal(2200, overview.RemainingMl);
    }

    [Fact]
    public async Task GetOverviewAsync_InheritsPreviousGoalForNewDate()
    {
        using DatabaseWorkspace workspace = new();
        WaterService service = workspace.CreateService();
        await service.SetDailyGoalAsync(new DateOnly(2026, 12, 19), 2100);

        WaterOverview overview = await service.GetOverviewAsync(new DateOnly(2026, 12, 20));

        Assert.Equal(2100, overview.TargetMl);
    }

    [Fact]
    public async Task GetOverviewAsync_StreakUsesConsecutiveLocalDates()
    {
        using DatabaseWorkspace workspace = new();
        WaterService service = workspace.CreateService();
        DateOnly today = DateOnly.FromDateTime(DateTime.Now);
        DateOnly twoDaysAgo = today.AddDays(-2);
        DateOnly yesterday = today.AddDays(-1);
        foreach (DateOnly date in new[] { twoDaysAgo, yesterday, today })
        {
            await service.SetDailyGoalAsync(date, 1000);
        }

        await service.AddIntakeAsync(1000, "Glass", LocalTime(twoDaysAgo, new TimeOnly(10, 0)));
        await service.AddIntakeAsync(1000, "Glass", LocalTime(yesterday, new TimeOnly(10, 0)));

        WaterOverview pendingToday = await service.GetOverviewAsync(today);
        Assert.False(pendingToday.GoalMet);
        Assert.Equal(2, pendingToday.StreakDays);

        await service.AddIntakeAsync(1000, "Glass", LocalTime(today, new TimeOnly(10, 0)));

        WaterOverview completedToday = await service.GetOverviewAsync(today);
        Assert.True(completedToday.GoalMet);
        Assert.Equal(3, completedToday.StreakDays);
    }

    [Fact]
    public async Task SetDailyGoalAsync_DoesNotRewritePreviousDates()
    {
        using DatabaseWorkspace workspace = new();
        WaterService service = workspace.CreateService();
        DateOnly firstDay = new(2026, 12, 18);
        DateOnly nextDay = firstDay.AddDays(1);
        await service.SetDailyGoalAsync(firstDay, 1800);

        await service.SetDailyGoalAsync(nextDay, 2500);

        Assert.Equal(1800, (await service.GetOverviewAsync(firstDay)).TargetMl);
        Assert.Equal(2500, (await service.GetOverviewAsync(nextDay)).TargetMl);
    }

    [Fact]
    public async Task SetDailyGoalAsync_RejectsNonPositiveTarget()
    {
        using DatabaseWorkspace workspace = new();
        WaterService service = workspace.CreateService();
        DateOnly date = new(2026, 12, 21);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.SetDailyGoalAsync(date, 0));

        using SomniaDbContext context = workspace.CreateFactory().CreateDbContext();
        Assert.Empty(await context.WaterDayGoals.ToArrayAsync());
    }

    [Fact]
    public async Task GetOverviewAsync_HandlesDaylightSavingBoundary()
    {
        using DatabaseWorkspace workspace = new();
        WaterService service = workspace.CreateService();
        DateOnly transitionDate = FindDaylightSavingTransitionDate();
        DateOnly followingDate = transitionDate.AddDays(1);
        await service.AddIntakeAsync(250, "Late", LocalTime(transitionDate, new TimeOnly(23, 30)));
        await service.AddIntakeAsync(400, "Early", LocalTime(followingDate, new TimeOnly(0, 30)));

        WaterOverview beforeTransition = await service.GetOverviewAsync(transitionDate);
        WaterOverview afterTransition = await service.GetOverviewAsync(followingDate);

        Assert.Equal(250, beforeTransition.TotalMl);
        Assert.Equal(400, afterTransition.TotalMl);
    }

    private static DateOnly FindDaylightSavingTransitionDate()
    {
        TimeZoneInfo timeZone = TimeZoneInfo.Local;
        for (int day = 2; day <= 365; day++)
        {
            DateOnly current = new(2026, 1, 1);
            current = current.AddDays(day);
            DateTime todayNoon = current.ToDateTime(new TimeOnly(12, 0));
            DateTime previousNoon = current.AddDays(-1).ToDateTime(new TimeOnly(12, 0));
            if (timeZone.GetUtcOffset(todayNoon) != timeZone.GetUtcOffset(previousNoon))
            {
                return current.AddDays(-1);
            }
        }

        return new DateOnly(2026, 3, 8);
    }

    private static DateTimeOffset LocalTime(DateOnly date, TimeOnly time)
    {
        DateTime localDateTime = date.ToDateTime(time, DateTimeKind.Unspecified);
        return new DateTimeOffset(localDateTime, TimeZoneInfo.Local.GetUtcOffset(localDateTime));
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
            using SomniaDbContext context = CreateFactory().CreateDbContext();
            context.Database.EnsureCreated();
        }

        private string DirectoryPath { get; }

        private string DatabasePath { get; }

        public IDbContextFactory<SomniaDbContext> CreateFactory() =>
            SomniaDatabase.CreateFactory(DatabasePath);

        public WaterService CreateService() => new(CreateFactory());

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
