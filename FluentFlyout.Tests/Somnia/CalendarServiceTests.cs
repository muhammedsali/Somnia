using System.IO;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Data;
using FluentFlyoutWPF.Somnia.Data.Entities;
using FluentFlyoutWPF.Somnia.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

namespace FluentFlyout.Tests.Somnia;

public sealed class CalendarServiceTests
{
    [Fact]
    public async Task CreateAsync_PersistsOneTimeEvent()
    {
        using DatabaseWorkspace workspace = new();
        CalendarService service = workspace.CreateService();
        CalendarEventDraft draft = CreateDraft(
            "Planning",
            new DateOnly(2026, 12, 22),
            new TimeOnly(10, 15),
            new TimeSpan(1, 30, 0));

        Guid eventId = await service.CreateAsync(draft);

        using SomniaDbContext reopenedContext = workspace.CreateFactory().CreateDbContext();
        CalendarEventEntity entity = await reopenedContext.CalendarEvents.SingleAsync();
        Assert.Equal("Planning", entity.Title);
        Assert.Equal(new DateTime(2026, 12, 22, 10, 15, 0), entity.StartAt);
        Assert.Equal(new DateTime(2026, 12, 22, 11, 45, 0), entity.EndAt);
        Assert.Equal("Meeting", entity.EventType);
        Assert.Equal("Room 4", entity.Location);
        Assert.Equal(RecurrenceFrequency.None, entity.Frequency);
        Assert.Single(await service.GetOccurrencesAsync(
            new DateOnly(2026, 12, 22),
            new DateOnly(2026, 12, 22)));
        Assert.NotEqual(Guid.Empty, eventId);
    }

    [Fact]
    public async Task GetOccurrencesAsync_ExpandsDailyAndWeeklyRules()
    {
        using DatabaseWorkspace workspace = new();
        CalendarService service = workspace.CreateService();
        await service.CreateAsync(CreateDraft(
            "Daily",
            new DateOnly(2026, 12, 21),
            new TimeOnly(9, 0),
            TimeSpan.FromMinutes(30),
            RecurrenceFrequency.Daily,
            interval: 2,
            endDate: new DateOnly(2026, 12, 26)));
        await service.CreateAsync(CreateDraft(
            "Weekly",
            new DateOnly(2026, 12, 21),
            new TimeOnly(13, 0),
            TimeSpan.FromHours(1),
            RecurrenceFrequency.Weekly,
            weekdays: [DayOfWeek.Monday, DayOfWeek.Wednesday],
            endDate: new DateOnly(2027, 1, 4)));

        IReadOnlyList<CalendarOccurrence> occurrences = await service.GetOccurrencesAsync(
            new DateOnly(2026, 12, 21),
            new DateOnly(2026, 12, 28));

        Assert.Equal(
            new[]
            {
                (new DateOnly(2026, 12, 21), "Daily"),
                (new DateOnly(2026, 12, 21), "Weekly"),
                (new DateOnly(2026, 12, 23), "Daily"),
                (new DateOnly(2026, 12, 23), "Weekly"),
                (new DateOnly(2026, 12, 25), "Daily"),
                (new DateOnly(2026, 12, 28), "Weekly")
            },
            occurrences.Select(occurrence => (DateOnly.FromDateTime(occurrence.StartAt), occurrence.Title)));
    }

    [Fact]
    public async Task GetOccurrencesAsync_RespectsWeekdaysAndEndDate()
    {
        using DatabaseWorkspace workspace = new();
        CalendarService service = workspace.CreateService();
        await service.CreateAsync(CreateDraft(
            "Weekdays",
            new DateOnly(2026, 12, 21),
            new TimeOnly(8, 0),
            TimeSpan.FromMinutes(15),
            RecurrenceFrequency.Weekly,
            weekdays: [DayOfWeek.Tuesday, DayOfWeek.Thursday],
            endDate: new DateOnly(2026, 12, 24)));

        IReadOnlyList<CalendarOccurrence> occurrences = await service.GetOccurrencesAsync(
            new DateOnly(2026, 12, 21),
            new DateOnly(2027, 1, 7));

        Assert.Equal(
            new[]
            {
                new DateOnly(2026, 12, 22),
                new DateOnly(2026, 12, 24)
            },
            occurrences.Select(occurrence => DateOnly.FromDateTime(occurrence.StartAt)));
    }

    [Fact]
    public async Task GetOccurrencesAsync_AnchorsWeeklyIntervalToMondayOfStartWeek()
    {
        using DatabaseWorkspace workspace = new();
        CalendarService service = workspace.CreateService();
        await service.CreateAsync(CreateDraft(
            "Biweekly",
            new DateOnly(2026, 12, 23),
            new TimeOnly(9, 0),
            TimeSpan.FromMinutes(30),
            RecurrenceFrequency.Weekly,
            interval: 2,
            weekdays: [DayOfWeek.Monday, DayOfWeek.Wednesday]));

        IReadOnlyList<CalendarOccurrence> occurrences = await service.GetOccurrencesAsync(
            new DateOnly(2026, 12, 23),
            new DateOnly(2027, 1, 7));

        Assert.Equal(
            new[]
            {
                new DateOnly(2026, 12, 23),
                new DateOnly(2027, 1, 4),
                new DateOnly(2027, 1, 6)
            },
            occurrences.Select(occurrence => DateOnly.FromDateTime(occurrence.StartAt)));
    }

    [Fact]
    public async Task CalendarRecurrenceMigration_PreservesExistingEvents()
    {
        using DatabaseWorkspace workspace = new(createDatabase: false);
        IDbContextFactory<SomniaDbContext> factory = workspace.CreateFactory();
        await using (SomniaDbContext oldContext = factory.CreateDbContext())
        {
            IMigrator migrator = oldContext.GetService<IMigrator>();
            await migrator.MigrateAsync("20261221162423_SomniaInitial");
            await oldContext.Database.ExecuteSqlRawAsync(
                """
                INSERT INTO CalendarEvents (Title, StartAt, EndAt, EventType, Location)
                VALUES ('Existing', '2026-12-22 10:00:00', '2026-12-22 11:00:00', 'Meeting', 'Room');
                """);
        }

        await new SomniaDatabaseInitializer(
                factory,
                new SomniaBackupService(workspace.DatabasePath))
            .InitializeAsync();

        await using SomniaDbContext reopenedContext = factory.CreateDbContext();
        CalendarEventEntity existing = await reopenedContext.CalendarEvents.SingleAsync();
        Assert.Equal("Existing", existing.Title);
        Assert.Equal(new DateTime(2026, 12, 22, 10, 0, 0), existing.StartAt);
        Assert.Equal(RecurrenceFrequency.None, existing.Frequency);
        Assert.Equal(1, existing.Interval);
        Assert.Null(existing.EndDate);
    }

    [Fact]
    public async Task UpdateSeries_ChangesAllOccurrences()
    {
        using DatabaseWorkspace workspace = new();
        CalendarService service = workspace.CreateService();
        Guid eventId = await service.CreateAsync(CreateDraft(
            "Before",
            new DateOnly(2026, 12, 21),
            new TimeOnly(9, 0),
            TimeSpan.FromMinutes(30),
            RecurrenceFrequency.Daily,
            endDate: new DateOnly(2026, 12, 23)));

        await service.UpdateAsync(eventId, CreateDraft(
            "After",
            new DateOnly(2026, 12, 21),
            new TimeOnly(11, 0),
            TimeSpan.FromHours(1),
            RecurrenceFrequency.Daily,
            endDate: new DateOnly(2026, 12, 23)));
        IReadOnlyList<CalendarOccurrence> occurrences = await service.GetOccurrencesAsync(
            new DateOnly(2026, 12, 21),
            new DateOnly(2026, 12, 23));

        Assert.Equal(3, occurrences.Count);
        Assert.All(occurrences, occurrence =>
        {
            Assert.Equal(eventId, occurrence.EventId);
            Assert.Equal("After", occurrence.Title);
            Assert.Equal(new TimeOnly(11, 0), TimeOnly.FromDateTime(occurrence.StartAt));
            Assert.Equal(TimeSpan.FromHours(1), occurrence.EndAt - occurrence.StartAt);
        });
    }

    private static CalendarEventDraft CreateDraft(
        string title,
        DateOnly startDate,
        TimeOnly startTime,
        TimeSpan duration,
        RecurrenceFrequency frequency = RecurrenceFrequency.None,
        int interval = 1,
        IReadOnlyList<DayOfWeek>? weekdays = null,
        DateOnly? endDate = null) =>
        new()
        {
            Title = title,
            StartDate = startDate,
            StartTime = startTime,
            Duration = duration,
            EventType = "Meeting",
            Location = "Room 4",
            Frequency = frequency,
            Interval = interval,
            SelectedWeekdays = weekdays ?? [],
            EndDate = endDate
        };

    private sealed class DatabaseWorkspace : IDisposable
    {
        public DatabaseWorkspace(bool createDatabase = true)
        {
            DirectoryPath = Path.Combine(
                Environment.CurrentDirectory,
                ".somnia-test-data",
                Guid.NewGuid().ToString("N"));
            DatabasePath = Path.Combine(DirectoryPath, "somnia.db");
            Directory.CreateDirectory(DirectoryPath);
            if (createDatabase)
            {
                using SomniaDbContext context = CreateFactory().CreateDbContext();
                context.Database.EnsureCreated();
            }
        }

        private string DirectoryPath { get; }

        public string DatabasePath { get; }

        public IDbContextFactory<SomniaDbContext> CreateFactory() =>
            SomniaDatabase.CreateFactory(DatabasePath);

        public CalendarService CreateService() => new(CreateFactory());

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
