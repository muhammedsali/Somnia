using CommunityToolkit.Mvvm.ComponentModel;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Data.Entities;
using FluentFlyoutWPF.Somnia.Services;

namespace FluentFlyoutWPF.Somnia.ViewModels;

public partial class TasksViewModel(TasksService tasksService) : ObservableObject
{
    [ObservableProperty]
    private IReadOnlyList<SomniaTaskEntity> tasks = [];

    [ObservableProperty]
    private TaskFilter filter;

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        Tasks = await tasksService.GetTasksAsync(Filter, cancellationToken);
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
}
