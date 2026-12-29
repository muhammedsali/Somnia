using SomniaWPF.Somnia.Contracts;
using SomniaWPF.Somnia.Data;
using SomniaWPF.Somnia.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace SomniaWPF.Somnia.Services;

// Yerel görev yönetimi servisi (Google Tasks senkronizasyonu ile uyumlu). // Local tasks service compatible with Google Tasks sync.
public sealed class TasksService(IDbContextFactory<SomniaDbContext> dbContextFactory)
{
    public async Task<IReadOnlyList<SomniaTaskEntity>> GetTasksAsync(
        TaskFilter filter,
        CancellationToken cancellationToken = default)
    {
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        IQueryable<SomniaTaskEntity> query = context.Tasks.Where(task => !task.IsDeleted);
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
            Notes = draft.Notes?.Trim() ?? string.Empty,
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

    public async Task UpdateByIdAsync(
        int taskId,
        TaskDraft draft,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ArgumentException.ThrowIfNullOrWhiteSpace(draft.Title);
        if (draft.Priority < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(draft), "Task priority cannot be negative.");
        }

        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        SomniaTaskEntity task = await context.Tasks.SingleOrDefaultAsync(
                candidate => candidate.Id == taskId && !candidate.IsDeleted,
                cancellationToken)
            ?? throw new KeyNotFoundException($"Task '{taskId}' was not found.");

        task.Title = draft.Title.Trim();
        task.Notes = draft.Notes?.Trim() ?? string.Empty;
        task.Category = draft.Category.Trim();
        task.Priority = draft.Priority;
        task.IsTopPriority = draft.IsTopPriority;
        task.DueAt = draft.DueAt;
        task.UpdatedAt = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task SetCompletedAsync(
        Guid taskId,
        bool completed,
        CancellationToken cancellationToken = default)
    {
        await SetCompletedByIdAsync(FromPublicId(taskId), completed, cancellationToken);
    }

    public async Task SetCompletedByIdAsync(
        int taskId,
        bool completed,
        CancellationToken cancellationToken = default)
    {
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        SomniaTaskEntity task = await context.Tasks.SingleOrDefaultAsync(
                candidate => candidate.Id == taskId && !candidate.IsDeleted,
                cancellationToken)
            ?? throw new KeyNotFoundException($"Task '{taskId}' was not found.");
        task.IsCompleted = completed;
        task.UpdatedAt = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
    }

    // Görevin önem derecesi (yıldız / Önemli) durumunu günceller.
    // Updates the task's importance (starred / Önemli) flag in SQLite.
    public async Task SetImportantByIdAsync(
        int taskId,
        bool isImportant,
        CancellationToken cancellationToken = default)
    {
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        SomniaTaskEntity task = await context.Tasks.SingleOrDefaultAsync(
                candidate => candidate.Id == taskId && !candidate.IsDeleted,
                cancellationToken)
            ?? throw new KeyNotFoundException($"Task '{taskId}' was not found.");
        task.IsTopPriority = isImportant;
        task.UpdatedAt = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
    }

    // Kullanıcının oluşturduğu özel görev listelerini ve görevlerdeki kategorileri birleştirerek döndürür.
    // Returns persisted custom task list names merged with distinct non-empty task categories.
    public async Task<IReadOnlyList<string>> GetCustomListsAsync(CancellationToken cancellationToken = default)
    {
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        List<string> storedLists = await context.TaskLists
            .OrderBy(list => list.CreatedAt)
            .ThenBy(list => list.Id)
            .Select(list => list.Name)
            .ToListAsync(cancellationToken);

        List<string> taskCategories = await context.Tasks
            .Where(task => !task.IsDeleted && task.Category != "")
            .Select(task => task.Category)
            .Distinct()
            .ToListAsync(cancellationToken);

        List<string> merged = [];
        HashSet<string> seen = new(StringComparer.CurrentCultureIgnoreCase);
        foreach (string name in storedLists.Concat(taskCategories))
        {
            string trimmed = name.Trim();
            if (!string.IsNullOrWhiteSpace(trimmed) && seen.Add(trimmed))
            {
                merged.Add(trimmed);
            }
        }

        return merged;
    }

    // Sol menüye yeni özel görev listesi ekler. // Creates a new custom task list in SQLite.
    public async Task<string> CreateCustomListAsync(string name, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        string trimmed = name.Trim();

        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        bool exists = (await context.TaskLists
            .Select(list => list.Name)
            .ToListAsync(cancellationToken))
            .Any(existing => string.Equals(existing, trimmed, StringComparison.CurrentCultureIgnoreCase));

        if (!exists)
        {
            context.TaskLists.Add(new TaskListEntity
            {
                Name = trimmed,
                CreatedAt = DateTime.UtcNow
            });
            await context.SaveChangesAsync(cancellationToken);
        }

        return trimmed;
    }

    // Özel görev listesini siler; içindeki görevler kaybolmadan genel Görevler listesine aktarılır.
    // Deletes a custom list while preserving its tasks inside the general Tasks list.
    public async Task DeleteCustomListAsync(string name, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        string trimmed = name.Trim();
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        List<TaskListEntity> matchingLists = (await context.TaskLists.ToListAsync(cancellationToken))
            .Where(list => string.Equals(list.Name, trimmed, StringComparison.CurrentCultureIgnoreCase))
            .ToList();
        if (matchingLists.Count > 0)
        {
            context.TaskLists.RemoveRange(matchingLists);
        }

        List<SomniaTaskEntity> matchingTasks = (await context.Tasks
                .Where(task => !task.IsDeleted && task.Category != "")
                .ToListAsync(cancellationToken))
            .Where(task => string.Equals(task.Category, trimmed, StringComparison.CurrentCultureIgnoreCase))
            .ToList();
        DateTime now = DateTime.UtcNow;
        foreach (SomniaTaskEntity task in matchingTasks)
        {
            task.Category = string.Empty;
            task.UpdatedAt = now;
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    // Görevi siler; Google Tasks ile eşleşmişse senkronizasyon için yumuşak silme uygular.
    // Deletes a task; soft-deletes if linked to Google Tasks so remote deletion propagates on sync.
    public async Task DeleteByIdAsync(int taskId, CancellationToken cancellationToken = default)
    {
        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        SomniaTaskEntity? task = await context.Tasks.SingleOrDefaultAsync(
            candidate => candidate.Id == taskId,
            cancellationToken);
        if (task is null)
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(task.GoogleTaskId))
        {
            task.IsDeleted = true;
            task.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            context.Tasks.Remove(task);
        }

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
