namespace FluentFlyoutWPF.Somnia.Sync.Gateways;

// Google Tasks API görev veri taşıyıcısı. // Data transfer object for a Google Tasks item.
public sealed record RemoteGoogleTask(
    string? Id,
    string TaskListId,
    string Title,
    string Notes,
    bool IsCompleted,
    DateTime? DueLocal,
    DateTime UpdatedAtUtc,
    bool IsDeleted);

// Google Tasks API v1 soyutlama arayüzü. // Abstraction gateway for Google Tasks API v1.
public interface IGoogleTasksGateway
{
    Task<IReadOnlyList<RemoteGoogleTask>> ListTasksAsync(CancellationToken cancellationToken = default);

    Task<RemoteGoogleTask> CreateTaskAsync(RemoteGoogleTask remoteTask, CancellationToken cancellationToken = default);

    Task<RemoteGoogleTask> UpdateTaskAsync(RemoteGoogleTask remoteTask, CancellationToken cancellationToken = default);

    Task DeleteTaskAsync(string taskListId, string googleTaskId, CancellationToken cancellationToken = default);
}
