using CommunityToolkit.Mvvm.ComponentModel;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Data.Entities;
using FluentFlyoutWPF.Somnia.Services;

namespace FluentFlyoutWPF.Somnia.ViewModels;

// Görevler sayfası ViewModel'i: filtreleme, oluşturma, tamamlama, silme ve ilerleme hesabı.
// Tasks page ViewModel supporting filtering, creation, completion, deletion, and progress metrics.
public partial class TasksViewModel(TasksService tasksService) : ObservableObject
{
    [ObservableProperty]
    private IReadOnlyList<SomniaTaskEntity> tasks = [];

    [ObservableProperty]
    private TaskFilter filter;

    [ObservableProperty]
    private int totalCount;

    [ObservableProperty]
    private int completedCount;

    [ObservableProperty]
    private int pendingCount;

    [ObservableProperty]
    private double completionPercent;

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<SomniaTaskEntity> allTasks = await tasksService.GetTasksAsync(TaskFilter.All, cancellationToken);
        TotalCount = allTasks.Count;
        CompletedCount = allTasks.Count(task => task.IsCompleted);
        PendingCount = TotalCount - CompletedCount;
        CompletionPercent = TotalCount > 0 ? Math.Round((double)CompletedCount * 100d / TotalCount, 0) : 0;

        Tasks = Filter switch
        {
            TaskFilter.Pending => allTasks.Where(task => !task.IsCompleted).ToArray(),
            TaskFilter.Completed => allTasks.Where(task => task.IsCompleted).ToArray(),
            _ => allTasks
        };
    }

    public async Task<Guid> CreateAsync(TaskDraft draft, CancellationToken cancellationToken = default)
    {
        Guid taskId = await tasksService.CreateAsync(draft, cancellationToken);
        await LoadAsync(cancellationToken);
        return taskId;
    }

    public async Task SetCompletedAsync(
        int taskId,
        bool completed,
        CancellationToken cancellationToken = default)
    {
        await tasksService.SetCompletedByIdAsync(taskId, completed, cancellationToken);
        await LoadAsync(cancellationToken);
    }

    public async Task DeleteAsync(int taskId, CancellationToken cancellationToken = default)
    {
        await tasksService.DeleteByIdAsync(taskId, cancellationToken);
        await LoadAsync(cancellationToken);
    }
}
