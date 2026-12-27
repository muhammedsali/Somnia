using System.IO;
using SomniaWPF.Somnia.Contracts;
using SomniaWPF.Somnia.Data;
using SomniaWPF.Somnia.Data.Entities;
using SomniaWPF.Somnia.Services;
using SomniaWPF.Somnia.ViewModels;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Somnia.Tests.Somnia;

public sealed class OrbitViewModelTests
{
    [Fact]
    public async Task RefreshAsync_UsesPersistedModuleSummaries()
    {
        using DatabaseWorkspace workspace = new();
        IDbContextFactory<SomniaDbContext> contextFactory = SomniaDatabase.CreateFactory(workspace.DatabasePath);
        await new SomniaDatabaseInitializer(
                contextFactory,
                new SomniaBackupService(workspace.DatabasePath))
            .InitializeAsync();
        OrbitService orbitService = new(contextFactory);
        NotesService notesService = new(contextFactory);
        FinanceService financeService = new(contextFactory);
        WaterService waterService = new(contextFactory);
        TasksService tasksService = new(contextFactory);
        CalendarService calendarService = new(contextFactory);

        await notesService.CreateNoteAsync(new NoteDraft { Title = "Persisted note" });
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        FinanceOverview emptyFinance = await financeService.GetOverviewAsync(today.Year, today.Month);
        Guid categoryId = emptyFinance.Categories.First().Id;
        await financeService.AddTransactionAsync(new FinanceTransactionDraft
        {
            Type = FinanceTransactionType.Income,
            CategoryId = categoryId,
            Amount = 75m,
            Title = "Persisted income",
            TransactionDate = today.ToDateTime(new TimeOnly(9, 0))
        });
        DateTime localIntakeTime = today.ToDateTime(new TimeOnly(10, 0), DateTimeKind.Unspecified);
        await waterService.AddIntakeAsync(
            350,
            "Glass",
            new DateTimeOffset(localIntakeTime, TimeZoneInfo.Local.GetUtcOffset(localIntakeTime)));
        await tasksService.CreateAsync(new TaskDraft { Title = "Pending task" });
        Guid completedTaskId = await tasksService.CreateAsync(new TaskDraft { Title = "Completed task" });
        await tasksService.SetCompletedAsync(completedTaskId, true);
        DateOnly tomorrow = today.AddDays(1);
        await calendarService.CreateAsync(new CalendarEventDraft
        {
            Title = "Upcoming event",
            StartDate = tomorrow,
            StartTime = new TimeOnly(11, 0),
            Duration = TimeSpan.FromHours(1),
            EventType = "Meeting",
            Location = "Local"
        });

        IDbContextFactory<SomniaDbContext> reopenedFactory = SomniaDatabase.CreateFactory(workspace.DatabasePath);
        OrbitViewModel viewModel = new(
            new OrbitService(reopenedFactory),
            new NotesService(reopenedFactory),
            new FinanceService(reopenedFactory),
            new WaterService(reopenedFactory),
            new TasksService(reopenedFactory),
            new CalendarService(reopenedFactory));

        await viewModel.RefreshAsync();

        Assert.Equal(6, viewModel.Orbit!.UsedSlots);
        Assert.Equal(1, viewModel.NotesCount);
        Assert.Equal(75m, viewModel.FinanceIncome);
        Assert.Equal(0m, viewModel.FinanceExpense);
        Assert.Equal(75m, viewModel.FinanceBalance);
        Assert.Equal(350, viewModel.WaterIntakeMl);
        Assert.Equal(1, viewModel.PendingTaskCount);
        Assert.Equal(1, viewModel.UpcomingEventCount);
        Assert.Equal(today, viewModel.UpcomingRangeStart);
        Assert.Equal(today.AddDays(6), viewModel.UpcomingRangeEnd);
        Assert.False(viewModel.HasSummaryErrors);
        Assert.True(viewModel.OpenModuleCommand.CanExecute("notes"));
        Assert.True(viewModel.OpenModuleCommand.CanExecute("focus"));
        Assert.False(viewModel.OpenModuleCommand.CanExecute("nonexistent"));
        Assert.Equal(6, viewModel.ActiveModuleCards.Count);
        Assert.Contains("Muhammed", viewModel.GreetingTitle, StringComparison.Ordinal);
        Assert.Contains("₺75", viewModel.ActiveModuleCards.Single(c => c.Id == "finance").LiveStatus, StringComparison.Ordinal);
        SomniaPageKey? requestedPage = null;
        viewModel.NavigationRequested += page => requestedPage = page;
        viewModel.OpenModuleCommand.Execute("notes");
        Assert.Equal(SomniaPageKey.Notes, requestedPage);
    }

    [Fact]
    public async Task RefreshAsync_ReportsUnavailableDataWithoutZeroSummaries()
    {
        using DatabaseWorkspace workspace = new();
        IDbContextFactory<SomniaDbContext> contextFactory = SomniaDatabase.CreateFactory(workspace.DatabasePath);
        OrbitViewModel viewModel = new(
            new OrbitService(contextFactory),
            new NotesService(contextFactory),
            new FinanceService(contextFactory),
            new WaterService(contextFactory),
            new TasksService(contextFactory),
            new CalendarService(contextFactory));

        await viewModel.RefreshAsync();

        Assert.True(viewModel.HasSummaryErrors);
        Assert.Null(viewModel.Orbit);
        Assert.Null(viewModel.NotesCount);
        Assert.Null(viewModel.FinanceIncome);
        Assert.Null(viewModel.WaterIntakeMl);
        Assert.Null(viewModel.PendingTaskCount);
        Assert.Null(viewModel.UpcomingEventCount);
    }

    [Fact]
    public async Task RefreshAsync_ContinuesWhenOneModuleSummaryFails()
    {
        using DatabaseWorkspace workspace = new();
        using DatabaseWorkspace notesWorkspace = new();
        IDbContextFactory<SomniaDbContext> contextFactory = SomniaDatabase.CreateFactory(workspace.DatabasePath);
        await new SomniaDatabaseInitializer(
                contextFactory,
                new SomniaBackupService(workspace.DatabasePath))
            .InitializeAsync();
        IDbContextFactory<SomniaDbContext> notesFactory = SomniaDatabase.CreateFactory(notesWorkspace.DatabasePath);
        OrbitViewModel viewModel = new(
            new OrbitService(contextFactory),
            new NotesService(notesFactory),
            new FinanceService(contextFactory),
            new WaterService(contextFactory),
            new TasksService(contextFactory),
            new CalendarService(contextFactory));

        await viewModel.RefreshAsync();

        Assert.True(viewModel.HasSummaryErrors);
        Assert.Null(viewModel.NotesCount);
        Assert.True(viewModel.FinanceAvailable);
        Assert.Equal(0m, viewModel.FinanceIncome);
        Assert.True(viewModel.WaterAvailable);
        Assert.True(viewModel.TasksAvailable);
        Assert.Equal(0, viewModel.PendingTaskCount);
        Assert.True(viewModel.CalendarAvailable);
        Assert.Equal(0, viewModel.UpcomingEventCount);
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

        private string DirectoryPath { get; }

        public string DatabasePath { get; }

        public void Dispose()
        {
            using (SqliteConnection connection = new($"Data Source={DatabasePath}"))
            {
                SqliteConnection.ClearPool(connection);
            }

            if (Directory.Exists(DirectoryPath))
            {
                Directory.Delete(DirectoryPath, recursive: true);
            }
        }
    }
}
