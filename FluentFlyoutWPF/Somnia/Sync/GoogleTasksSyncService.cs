using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Data;
using FluentFlyoutWPF.Somnia.Data.Entities;
using FluentFlyoutWPF.Somnia.Sync.Gateways;
using Microsoft.EntityFrameworkCore;

namespace FluentFlyoutWPF.Somnia.Sync;

// Görevleri SQLite ile Google Tasks API v1 arasında Last-Write-Wins ile çift yönlü eşitler.
// Synchronizes tasks bidirectionally between SQLite and Google Tasks API v1 using Last-Write-Wins.
public sealed class GoogleTasksSyncService(IDbContextFactory<SomniaDbContext> dbContextFactory)
{
    public async Task<ModuleSyncStats> SyncAsync(
        IGoogleTasksGateway gateway,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(gateway);

        int pushed = 0;
        int pulled = 0;
        int deleted = 0;

        IReadOnlyList<RemoteGoogleTask> remoteTasks = await gateway.ListTasksAsync(cancellationToken);
        Dictionary<string, RemoteGoogleTask> remoteById = remoteTasks
            .Where(item => !string.IsNullOrWhiteSpace(item.Id))
            .ToDictionary(item => item.Id!, StringComparer.Ordinal);

        await using SomniaDbContext context = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        List<SomniaTaskEntity> localTasks = await context.Tasks.ToListAsync(cancellationToken);
        HashSet<string> handledRemoteIds = new(StringComparer.Ordinal);

        foreach (SomniaTaskEntity local in localTasks)
        {
            if (local.IsDeleted)
            {
                if (!string.IsNullOrWhiteSpace(local.GoogleTaskId))
                {
                    handledRemoteIds.Add(local.GoogleTaskId);
                    if (remoteById.TryGetValue(local.GoogleTaskId, out RemoteGoogleTask? existingRemote) &&
                        !existingRemote.IsDeleted)
                    {
                        await gateway.DeleteTaskAsync(
                            local.GoogleTaskListId ?? GoogleTasksApiGateway.DefaultTaskListId,
                            local.GoogleTaskId,
                            cancellationToken);
                    }

                    deleted++;
                }

                context.Tasks.Remove(local);
                continue;
            }

            if (string.IsNullOrWhiteSpace(local.GoogleTaskId))
            {
                RemoteGoogleTask created = await gateway.CreateTaskAsync(ToRemote(local), cancellationToken);
                local.GoogleTaskId = created.Id;
                local.GoogleTaskListId = created.TaskListId;
                local.UpdatedAt = DateTime.SpecifyKind(created.UpdatedAtUtc, DateTimeKind.Utc);
                if (!string.IsNullOrWhiteSpace(created.Id))
                {
                    handledRemoteIds.Add(created.Id);
                }

                pushed++;
                continue;
            }

            handledRemoteIds.Add(local.GoogleTaskId);
            if (!remoteById.TryGetValue(local.GoogleTaskId, out RemoteGoogleTask? remote) || remote.IsDeleted)
            {
                context.Tasks.Remove(local);
                deleted++;
                continue;
            }

            DateTime localUpdatedUtc = DateTime.SpecifyKind(local.UpdatedAt, DateTimeKind.Utc);
            DateTime remoteUpdatedUtc = DateTime.SpecifyKind(remote.UpdatedAtUtc, DateTimeKind.Utc);

            if (localUpdatedUtc > remoteUpdatedUtc.AddSeconds(1))
            {
                RemoteGoogleTask updated = await gateway.UpdateTaskAsync(ToRemote(local), cancellationToken);
                local.UpdatedAt = DateTime.SpecifyKind(updated.UpdatedAtUtc, DateTimeKind.Utc);
                pushed++;
            }
            else if (remoteUpdatedUtc > localUpdatedUtc.AddSeconds(1))
            {
                ApplyRemoteToLocal(remote, local);
                pulled++;
            }
        }

        foreach (RemoteGoogleTask remote in remoteTasks)
        {
            if (remote.IsDeleted || string.IsNullOrWhiteSpace(remote.Id) || handledRemoteIds.Contains(remote.Id))
            {
                continue;
            }

            DateTime now = DateTime.UtcNow;
            SomniaTaskEntity newLocal = new()
            {
                GoogleTaskId = remote.Id,
                GoogleTaskListId = remote.TaskListId,
                Category = "Google Görevler",
                CreatedAt = now
            };
            ApplyRemoteToLocal(remote, newLocal);
            context.Tasks.Add(newLocal);
            pulled++;
        }

        await context.SaveChangesAsync(cancellationToken);
        return new ModuleSyncStats("Görevler", pushed, pulled, deleted, Succeeded: true);
    }

    private static RemoteGoogleTask ToRemote(SomniaTaskEntity local) =>
        new(
            local.GoogleTaskId,
            local.GoogleTaskListId ?? GoogleTasksApiGateway.DefaultTaskListId,
            local.Title,
            local.Notes,
            local.IsCompleted,
            local.DueAt,
            DateTime.SpecifyKind(local.UpdatedAt, DateTimeKind.Utc),
            IsDeleted: false);

    private static void ApplyRemoteToLocal(RemoteGoogleTask remote, SomniaTaskEntity local)
    {
        local.Title = string.IsNullOrWhiteSpace(remote.Title) ? "(Başlıksız Görev)" : remote.Title.Trim();
        local.Notes = remote.Notes?.Trim() ?? string.Empty;
        local.IsCompleted = remote.IsCompleted;
        local.DueAt = remote.DueLocal;
        local.UpdatedAt = DateTime.SpecifyKind(remote.UpdatedAtUtc, DateTimeKind.Utc);
    }
}
