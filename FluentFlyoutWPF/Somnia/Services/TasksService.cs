using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Data;
using FluentFlyoutWPF.Somnia.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace FluentFlyoutWPF.Somnia.Services;

public sealed class TasksService(IDbContextFactory<SomniaDbContext> dbContextFactory)
{
    public async Task<IReadOnlyList<SomniaTaskEntity>> GetTasksAsync(
        TaskFilter filter,
        CancellationToken cancellationToken = default)
    {
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        IQueryable<SomniaTaskEntity> query = context.Tasks;
        query = filter switch
        {
            TaskFilter.All => query,
            TaskFilter.Pending => query.Where(task => !task.IsCompleted),
            TaskFilter.Completed => query.Where(task => task.IsCompleted),
            _ => throw new ArgumentOutOfRangeException(nameof(filter), filter, "Unknown task filter.")
        };

        return await query
            .OrderByDescending(task => task.IsTopPriority)
            .ThenByDescending(task => task.Priority)
            .ThenBy(task => task.DueAt)
            .ThenBy(task => task.Id)
            .ToArrayAsync(cancellationToken);
    }

    public async Task<Guid> CreateAsync(TaskDraft draft, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ArgumentException.ThrowIfNullOrWhiteSpace(draft.Title);
        if (draft.Priority < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(draft), "Task priority cannot be negative.");
        }

        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        DateTime now = DateTime.UtcNow;
        SomniaTaskEntity task = new()
        {
            Title = draft.Title.Trim(),
            Category = draft.Category.Trim(),
            Priority = draft.Priority,
            IsTopPriority = draft.IsTopPriority,
            DueAt = draft.DueAt,
            CreatedAt = now,
            UpdatedAt = now
        };
        context.Tasks.Add(task);
        await context.SaveChangesAsync(cancellationToken);
        return ToPublicId(task.Id);
    }

    public async Task SetCompletedAsync(
        Guid taskId,
        bool completed,
        CancellationToken cancellationToken = default)
    {
        await SetCompletedByIdAsync(FromPublicId(taskId), completed, cancellationToken);
    }

    internal async Task SetCompletedByIdAsync(
        int taskId,
        bool completed,
        CancellationToken cancellationToken = default)
    {
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        SomniaTaskEntity task = await context.Tasks.SingleOrDefaultAsync(
                candidate => candidate.Id == taskId,
                cancellationToken)
            ?? throw new KeyNotFoundException($"Task '{taskId}' was not found.");
        task.IsCompleted = completed;
        task.UpdatedAt = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
    }

    private static Guid ToPublicId(int id) =>
        new(id, (short)0x544B, 0, new byte[8]);

    private static int FromPublicId(Guid id)
    {
        byte[] bytes = id.ToByteArray();
        byte[] expected = ToPublicId(1).ToByteArray();
        int entityId = BitConverter.ToInt32(bytes, 0);
        if (id == Guid.Empty || !bytes.Skip(4).SequenceEqual(expected.Skip(4)) || entityId <= 0)
        {
            throw new ArgumentException("The identifier is not a valid Somnia task identifier.", nameof(id));
        }

        return entityId;
    }
}
