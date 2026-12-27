using System.Globalization;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Services;
using Google.Apis.Tasks.v1;
using GoogleTask = Google.Apis.Tasks.v1.Data.Task;

namespace FluentFlyoutWPF.Somnia.Sync.Gateways;

// Resmi Google.Apis.Tasks.v1 istemcisi ile gerçek Google Tasks ağ geçidi.
// Live Google Tasks API v1 gateway powered by official Google.Apis.Tasks.v1 client.
public sealed class GoogleTasksApiGateway(UserCredential credential) : IGoogleTasksGateway, IDisposable
{
    public const string DefaultTaskListId = "@default";

    private readonly TasksService tasksService = new(new BaseClientService.Initializer
    {
        HttpClientInitializer = credential,
        ApplicationName = "Somnia"
    });

    public async Task<IReadOnlyList<RemoteGoogleTask>> ListTasksAsync(CancellationToken cancellationToken = default)
    {
        List<RemoteGoogleTask> results = [];
        string? pageToken = null;

        do
        {
            TasksResource.ListRequest request = tasksService.Tasks.List(DefaultTaskListId);
            request.ShowCompleted = true;
            request.ShowHidden = true;
            request.ShowDeleted = true;
            request.MaxResults = 100;
            request.PageToken = pageToken;

            var response = await request.ExecuteAsync(cancellationToken);
            if (response.Items is not null)
            {
                foreach (GoogleTask item in response.Items)
                {
                    if (!string.IsNullOrWhiteSpace(item.Id))
                    {
                        results.Add(MapFromGoogle(item, DefaultTaskListId));
                    }
                }
            }

            pageToken = response.NextPageToken;
        } while (!string.IsNullOrEmpty(pageToken));

        return results;
    }

    public async Task<RemoteGoogleTask> CreateTaskAsync(
        RemoteGoogleTask remoteTask,
        CancellationToken cancellationToken = default)
    {
        string listId = string.IsNullOrWhiteSpace(remoteTask.TaskListId) ? DefaultTaskListId : remoteTask.TaskListId;
        GoogleTask created = await tasksService.Tasks
            .Insert(MapToGoogle(remoteTask), listId)
            .ExecuteAsync(cancellationToken);
        return MapFromGoogle(created, listId);
    }

    public async Task<RemoteGoogleTask> UpdateTaskAsync(
        RemoteGoogleTask remoteTask,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(remoteTask.Id);
        string listId = string.IsNullOrWhiteSpace(remoteTask.TaskListId) ? DefaultTaskListId : remoteTask.TaskListId;
        GoogleTask payload = MapToGoogle(remoteTask);
        payload.Id = remoteTask.Id;
        GoogleTask updated = await tasksService.Tasks
            .Update(payload, listId, remoteTask.Id)
            .ExecuteAsync(cancellationToken);
        return MapFromGoogle(updated, listId);
    }

    public async Task DeleteTaskAsync(
        string taskListId,
        string googleTaskId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(googleTaskId);
        string listId = string.IsNullOrWhiteSpace(taskListId) ? DefaultTaskListId : taskListId;
        await tasksService.Tasks
            .Delete(listId, googleTaskId)
            .ExecuteAsync(cancellationToken);
    }

    public void Dispose() => tasksService.Dispose();

    private static GoogleTask MapToGoogle(RemoteGoogleTask source)
    {
        string? dueIso = source.DueLocal is DateTime due
            ? new DateTimeOffset(DateTime.SpecifyKind(due.Date, DateTimeKind.Utc))
                .ToString("yyyy-MM-dd'T'00:00:00.000'Z'", CultureInfo.InvariantCulture)
            : null;

        return new GoogleTask
        {
            Title = source.Title,
            Notes = source.Notes,
            Status = source.IsCompleted ? "completed" : "needsAction",
            Due = dueIso,
            Completed = source.IsCompleted
                ? DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture)
                : null
        };
    }

    private static RemoteGoogleTask MapFromGoogle(GoogleTask item, string taskListId)
    {
        DateTime updatedUtc = DateTime.TryParse(
            item.Updated,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
            out DateTime parsedUpdated)
            ? DateTime.SpecifyKind(parsedUpdated, DateTimeKind.Utc)
            : DateTime.UtcNow;

        DateTime? dueLocal = null;
        if (!string.IsNullOrWhiteSpace(item.Due) &&
            DateTimeOffset.TryParse(item.Due, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTimeOffset parsedDue))
        {
            dueLocal = DateTime.SpecifyKind(parsedDue.UtcDateTime.Date.AddHours(9), DateTimeKind.Local);
        }

        return new RemoteGoogleTask(
            item.Id,
            taskListId,
            item.Title ?? "(Başlıksız Görev)",
            item.Notes ?? string.Empty,
            string.Equals(item.Status, "completed", StringComparison.OrdinalIgnoreCase),
            dueLocal,
            updatedUtc,
            item.Deleted == true);
    }
}
