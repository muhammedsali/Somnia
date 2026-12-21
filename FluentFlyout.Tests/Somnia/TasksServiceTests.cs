using System.IO;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Data;
using FluentFlyoutWPF.Somnia.Data.Entities;
using FluentFlyoutWPF.Somnia.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FluentFlyout.Tests.Somnia;

public sealed class TasksServiceTests
{
    [Fact]
    public async Task CreateAndToggleTask_PersistsAfterReopen()
    {
        using DatabaseWorkspace workspace = new();
        TasksService service = workspace.CreateService();
        DateTime dueAt = new(2026, 12, 23, 9, 30, 0, DateTimeKind.Local);

        Guid taskId = await service.CreateAsync(new TaskDraft
        {
            Title = "Prepare presentation",
            Category = "Work",
            Priority = 2,
            IsTopPriority = true,
            DueAt = dueAt
        });
        await service.SetCompletedAsync(taskId, true);

        using SomniaDbContext reopenedContext = workspace.CreateFactory().CreateDbContext();
        SomniaTaskEntity task = await reopenedContext.Tasks.SingleAsync();
        Assert.Equal("Prepare presentation", task.Title);
        Assert.Equal("Work", task.Category);
        Assert.Equal(2, task.Priority);
        Assert.True(task.IsTopPriority);
        Assert.Equal(dueAt, task.DueAt);
        Assert.True(task.IsCompleted);
        Assert.NotEqual(default, task.CreatedAt);
        Assert.NotEqual(default, task.UpdatedAt);
    }

    [Fact]
    public async Task GetTasksAsync_FiltersPendingAndCompleted()
    {
        using DatabaseWorkspace workspace = new();
        TasksService service = workspace.CreateService();
        await service.CreateAsync(new TaskDraft { Title = "Pending" });
        Guid completedId = await service.CreateAsync(new TaskDraft { Title = "Completed" });
        await service.SetCompletedAsync(completedId, true);

        IReadOnlyList<SomniaTaskEntity> pending = await service.GetTasksAsync(TaskFilter.Pending);
        IReadOnlyList<SomniaTaskEntity> completed = await service.GetTasksAsync(TaskFilter.Completed);

        Assert.Equal("Pending", Assert.Single(pending).Title);
        Assert.Equal("Completed", Assert.Single(completed).Title);
    }

    [Fact]
    public async Task GetTasksAsync_OrdersTopPrioritiesFirst()
    {
        using DatabaseWorkspace workspace = new();
        TasksService service = workspace.CreateService();
        await service.CreateAsync(new TaskDraft { Title = "Ordinary" });
        await service.CreateAsync(new TaskDraft { Title = "Top", IsTopPriority = true });

        IReadOnlyList<SomniaTaskEntity> tasks = await service.GetTasksAsync(TaskFilter.All);

        Assert.Equal(["Top", "Ordinary"], tasks.Select(task => task.Title));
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

        public TasksService CreateService() => new(CreateFactory());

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
