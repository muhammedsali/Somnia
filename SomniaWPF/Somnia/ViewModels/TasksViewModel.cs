// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SomniaWPF.Somnia.Contracts;
using SomniaWPF.Somnia.Data.Entities;
using SomniaWPF.Somnia.Services;
using Wpf.Ui.Controls;

namespace SomniaWPF.Somnia.ViewModels;

// Outlook / Microsoft To Do tarzı Görevler sayfası ViewModel katmanı.
// ViewModel for the Outlook / Microsoft To Do style Tasks workspace (smart lists, custom lists, collapsible Completed group).
public partial class TasksViewModel : ObservableObject
{
    private readonly TasksService tasksService;
    private readonly Func<DateTime> clock;
    private IReadOnlyList<SomniaTaskEntity> allTasksCache = [];
    private IReadOnlyList<string> customListNamesCache = [];

    public TasksViewModel(TasksService tasksService, Func<DateTime>? clock = null)
    {
        this.tasksService = tasksService ?? throw new ArgumentNullException(nameof(tasksService));
        this.clock = clock ?? (() => DateTime.Now);
        SortChoices =
        [
            new(TaskSortOption.Importance, "Önem derecesi"),
            new(TaskSortOption.DueDate, "Son tarih"),
            new(TaskSortOption.Alphabetical, "Alfabetik"),
            new(TaskSortOption.NewestFirst, "En yeni")
        ];
    }

    public IReadOnlyList<TaskSortChoice> SortChoices { get; }

    // Mevcut geriye dönük uyumlu özellikler. // Backward-compatible properties preserved for existing callers/tests.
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

    // --- Outlook To Do Sol Kenar Çubuğu & Liste Seçimi (Sidebar & Active List) ---
    [ObservableProperty]
    private TaskSmartListKind selectedListKind = TaskSmartListKind.AllTasks;

    [ObservableProperty]
    private string? selectedCustomListName;

    [ObservableProperty]
    private string activeListTitle = "Görevler";

    [ObservableProperty]
    private SymbolRegular activeListIcon = SymbolRegular.Home24;

    [ObservableProperty]
    private IReadOnlyList<TaskSidebarListItem> smartLists = [];

    [ObservableProperty]
    private IReadOnlyList<TaskSidebarListItem> customLists = [];

    [ObservableProperty]
    private string newListName = string.Empty;

    // --- Görünüm Modu (Tablo / Liste), Sıralama ve Arama ---
    [ObservableProperty]
    private TaskViewLayoutMode viewMode = TaskViewLayoutMode.Table;

    public bool IsTableView => ViewMode == TaskViewLayoutMode.Table;

    public bool IsListView => ViewMode == TaskViewLayoutMode.List;

    partial void OnViewModeChanged(TaskViewLayoutMode value)
    {
        OnPropertyChanged(nameof(IsTableView));
        OnPropertyChanged(nameof(IsListView));
    }

    [ObservableProperty]
    private TaskSortOption sortOption = TaskSortOption.Importance;

    partial void OnSortOptionChanged(TaskSortOption value) => RebuildVisibleCollections();

    [ObservableProperty]
    private string searchText = string.Empty;

    partial void OnSearchTextChanged(string value) => RebuildVisibleCollections();

    // --- Tek Satır "+ Görev ekle" Hızlı Oluşturucu (Inline Quick Add Bar) ---
    [ObservableProperty]
    private string quickTaskTitle = string.Empty;

    [ObservableProperty]
    private DateTime? quickTaskDueDate;

    [ObservableProperty]
    private bool quickTaskImportant;

    // --- Ana Bölünmüş Görev Listeleri: Yapılacaklar + Açılır "Tamamlandı N" ---
    // --- Main Split Task Lists: Active Pending + Collapsible "Completed N" ---
    [ObservableProperty]
    private IReadOnlyList<TaskRowItem> pendingTaskItems = [];

    [ObservableProperty]
    private IReadOnlyList<TaskRowItem> completedTaskItems = [];

    [ObservableProperty]
    private int activePendingCount;

    [ObservableProperty]
    private int activeCompletedCount;

    [ObservableProperty]
    private bool hasCompletedInActiveList;

    [ObservableProperty]
    private bool isCompletedSectionExpanded = true;

    [ObservableProperty]
    private bool isActiveListEmpty;

    // --- Sağ Detay / Düzenleme Paneli (Slide-Over Task Details Inspector) ---
    [ObservableProperty]
    private bool isDetailPaneOpen;

    [ObservableProperty]
    private int? editingTaskId;

    [ObservableProperty]
    private string editingTitle = string.Empty;

    [ObservableProperty]
    private string editingNotes = string.Empty;

    [ObservableProperty]
    private string editingCategory = string.Empty;

    [ObservableProperty]
    private DateTime? editingDueDate;

    [ObservableProperty]
    private bool editingImportant;

    [ObservableProperty]
    private string statusMessage = string.Empty;

    [ObservableProperty]
    private bool hasStatusMessage;

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        allTasksCache = await tasksService.GetTasksAsync(TaskFilter.All, cancellationToken);
        customListNamesCache = await tasksService.GetCustomListsAsync(cancellationToken);

        TotalCount = allTasksCache.Count;
        CompletedCount = allTasksCache.Count(task => task.IsCompleted);
        PendingCount = TotalCount - CompletedCount;
        CompletionPercent = TotalCount > 0 ? Math.Round((double)CompletedCount * 100d / TotalCount, 0) : 0;

        Tasks = Filter switch
        {
            TaskFilter.Pending => allTasksCache.Where(task => !task.IsCompleted).ToArray(),
            TaskFilter.Completed => allTasksCache.Where(task => task.IsCompleted).ToArray(),
            _ => allTasksCache
        };

        // Seçili özel liste silindiyse genel Görevler listesine güvenle dön.
        // Fall back safely to AllTasks if the selected custom list was deleted.
        if (SelectedListKind == TaskSmartListKind.Custom &&
            (string.IsNullOrWhiteSpace(SelectedCustomListName) ||
             !customListNamesCache.Any(n => string.Equals(n, SelectedCustomListName, StringComparison.CurrentCultureIgnoreCase))))
        {
            SelectedListKind = TaskSmartListKind.AllTasks;
            SelectedCustomListName = null;
        }

        RebuildSidebar();
        RebuildVisibleCollections();
    }

    [RelayCommand]
    private void SelectList(TaskSidebarListItem? item)
    {
        if (item is null)
        {
            return;
        }

        SelectedListKind = item.Kind;
        SelectedCustomListName = item.IsCustom ? item.Name : null;
        IsDetailPaneOpen = false;
        EditingTaskId = null;
        RebuildSidebar();
        RebuildVisibleCollections();
    }

    [RelayCommand]
    private void SelectViewMode(TaskViewLayoutMode mode) => ViewMode = mode;

    [RelayCommand]
    private void ToggleCompletedSection() => IsCompletedSectionExpanded = !IsCompletedSectionExpanded;

    [RelayCommand]
    private void ToggleQuickImportant() => QuickTaskImportant = !QuickTaskImportant;

    [RelayCommand]
    private async Task QuickAddTaskAsync()
    {
        if (string.IsNullOrWhiteSpace(QuickTaskTitle))
        {
            return;
        }

        DateTime now = clock();
        DateTime? resolvedDueAt = QuickTaskDueDate.HasValue
            ? DateTime.SpecifyKind(QuickTaskDueDate.Value.Date.AddHours(18), DateTimeKind.Local)
            : (SelectedListKind is TaskSmartListKind.MyDay or TaskSmartListKind.Planned
                ? DateTime.SpecifyKind(now.Date.AddHours(18), DateTimeKind.Local)
                : null);

        bool resolvedImportant = QuickTaskImportant || SelectedListKind == TaskSmartListKind.Important;
        string resolvedCategory = SelectedListKind == TaskSmartListKind.Custom
            ? (SelectedCustomListName ?? string.Empty)
            : string.Empty;

        await tasksService.CreateAsync(new TaskDraft
        {
            Title = QuickTaskTitle.Trim(),
            Notes = string.Empty,
            Category = resolvedCategory,
            Priority = resolvedImportant ? 1 : 0,
            IsTopPriority = resolvedImportant,
            DueAt = resolvedDueAt
        });

        QuickTaskTitle = string.Empty;
        QuickTaskDueDate = null;
        QuickTaskImportant = false;
        await LoadAsync();
    }

    [RelayCommand]
    private async Task CreateCustomListAsync()
    {
        if (string.IsNullOrWhiteSpace(NewListName))
        {
            return;
        }

        string created = await tasksService.CreateCustomListAsync(NewListName);
        NewListName = string.Empty;
        SelectedListKind = TaskSmartListKind.Custom;
        SelectedCustomListName = created;
        await LoadAsync();
    }

    [RelayCommand]
    private async Task DeleteCustomListAsync(string? listName)
    {
        if (string.IsNullOrWhiteSpace(listName))
        {
            return;
        }

        await tasksService.DeleteCustomListAsync(listName);
        if (SelectedListKind == TaskSmartListKind.Custom &&
            string.Equals(SelectedCustomListName, listName, StringComparison.CurrentCultureIgnoreCase))
        {
            SelectedListKind = TaskSmartListKind.AllTasks;
            SelectedCustomListName = null;
        }

        await LoadAsync();
        StatusMessage = $"\"{listName}\" listesi silindi; içindeki görevler Görevler listesinde korundu.";
        HasStatusMessage = true;
    }

    [RelayCommand]
    private async Task ToggleTaskCompletedAsync(int taskId)
    {
        SomniaTaskEntity? task = allTasksCache.FirstOrDefault(t => t.Id == taskId);
        if (task is null)
        {
            return;
        }

        await tasksService.SetCompletedByIdAsync(taskId, !task.IsCompleted);
        await LoadAsync();
    }

    [RelayCommand]
    private async Task ToggleTaskImportantAsync(int taskId)
    {
        SomniaTaskEntity? task = allTasksCache.FirstOrDefault(t => t.Id == taskId);
        if (task is null)
        {
            return;
        }

        await tasksService.SetImportantByIdAsync(taskId, !task.IsTopPriority);
        await LoadAsync();
    }

    [RelayCommand]
    private async Task DeleteTaskItemAsync(int taskId)
    {
        await tasksService.DeleteByIdAsync(taskId);
        if (EditingTaskId == taskId)
        {
            IsDetailPaneOpen = false;
            EditingTaskId = null;
        }

        await LoadAsync();
    }

    [RelayCommand]
    private void OpenTaskDetails(int taskId)
    {
        SomniaTaskEntity? task = allTasksCache.FirstOrDefault(t => t.Id == taskId);
        if (task is null)
        {
            return;
        }

        EditingTaskId = task.Id;
        EditingTitle = task.Title;
        EditingNotes = task.Notes;
        EditingCategory = task.Category;
        EditingDueDate = task.DueAt?.Date;
        EditingImportant = task.IsTopPriority;
        IsDetailPaneOpen = true;
        RebuildVisibleCollections();
    }

    [RelayCommand]
    private void CloseTaskDetails()
    {
        IsDetailPaneOpen = false;
        EditingTaskId = null;
        RebuildVisibleCollections();
    }

    [RelayCommand]
    private async Task SaveTaskDetailsAsync()
    {
        if (EditingTaskId is not int id || string.IsNullOrWhiteSpace(EditingTitle))
        {
            return;
        }

        SomniaTaskEntity? existing = allTasksCache.FirstOrDefault(t => t.Id == id);
        if (existing is null)
        {
            return;
        }

        DateTime? dueAt = EditingDueDate.HasValue
            ? DateTime.SpecifyKind(
                EditingDueDate.Value.Date + (existing.DueAt?.TimeOfDay ?? TimeSpan.FromHours(18)),
                DateTimeKind.Local)
            : null;

        await tasksService.UpdateByIdAsync(id, new TaskDraft
        {
            Title = EditingTitle.Trim(),
            Notes = EditingNotes?.Trim() ?? string.Empty,
            Category = EditingCategory?.Trim() ?? string.Empty,
            Priority = EditingImportant ? Math.Max(1, existing.Priority) : existing.Priority,
            IsTopPriority = EditingImportant,
            DueAt = dueAt
        });

        IsDetailPaneOpen = false;
        EditingTaskId = null;
        await LoadAsync();
        StatusMessage = "Görev güncellendi.";
        HasStatusMessage = true;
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

    private void RebuildSidebar()
    {
        DateOnly today = DateOnly.FromDateTime(clock());
        int myDayCount = allTasksCache.Count(t => !t.IsCompleted && IsInMyDay(t, today));
        int importantCount = allTasksCache.Count(t => !t.IsCompleted && t.IsTopPriority);
        int plannedCount = allTasksCache.Count(t => !t.IsCompleted && t.DueAt.HasValue);
        int allPendingCount = allTasksCache.Count(t => !t.IsCompleted);

        SmartLists =
        [
            new(TaskSmartListKind.MyDay, "myday", "Günüm", SymbolRegular.WeatherSunny24, myDayCount,
                SelectedListKind == TaskSmartListKind.MyDay, IsCustom: false),
            new(TaskSmartListKind.Important, "important", "Önemli", SymbolRegular.Sparkle24, importantCount,
                SelectedListKind == TaskSmartListKind.Important, IsCustom: false),
            new(TaskSmartListKind.Planned, "planned", "Planlanan", SymbolRegular.CalendarLtr24, plannedCount,
                SelectedListKind == TaskSmartListKind.Planned, IsCustom: false),
            new(TaskSmartListKind.AllTasks, "tasks", "Görevler", SymbolRegular.Home24, allPendingCount,
                SelectedListKind == TaskSmartListKind.AllTasks, IsCustom: false)
        ];

        CustomLists = customListNamesCache
            .Select(name =>
            {
                int count = allTasksCache.Count(t =>
                    !t.IsCompleted &&
                    string.Equals(t.Category, name, StringComparison.CurrentCultureIgnoreCase));
                bool selected = SelectedListKind == TaskSmartListKind.Custom &&
                                string.Equals(SelectedCustomListName, name, StringComparison.CurrentCultureIgnoreCase);
                return new TaskSidebarListItem(
                    TaskSmartListKind.Custom,
                    $"custom:{name}",
                    name,
                    SymbolRegular.TaskListSquareLtr24,
                    count,
                    selected,
                    IsCustom: true);
            })
            .ToArray();

        (ActiveListTitle, ActiveListIcon) = SelectedListKind switch
        {
            TaskSmartListKind.MyDay => ("Günüm", SymbolRegular.WeatherSunny24),
            TaskSmartListKind.Important => ("Önemli", SymbolRegular.Sparkle24),
            TaskSmartListKind.Planned => ("Planlanan", SymbolRegular.CalendarLtr24),
            TaskSmartListKind.Custom when !string.IsNullOrWhiteSpace(SelectedCustomListName) =>
                (SelectedCustomListName!, SymbolRegular.TaskListSquareLtr24),
            _ => ("Görevler", SymbolRegular.Home24)
        };
    }

    private void RebuildVisibleCollections()
    {
        DateOnly today = DateOnly.FromDateTime(clock());
        IEnumerable<SomniaTaskEntity> scoped = SelectedListKind switch
        {
            TaskSmartListKind.MyDay => allTasksCache.Where(t => IsInMyDay(t, today)),
            TaskSmartListKind.Important => allTasksCache.Where(t => t.IsTopPriority),
            TaskSmartListKind.Planned => allTasksCache.Where(t => t.DueAt.HasValue),
            TaskSmartListKind.Custom when !string.IsNullOrWhiteSpace(SelectedCustomListName) =>
                allTasksCache.Where(t => string.Equals(t.Category, SelectedCustomListName, StringComparison.CurrentCultureIgnoreCase)),
            _ => allTasksCache
        };

        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            string query = SearchText.Trim();
            scoped = scoped.Where(t =>
                t.Title.Contains(query, StringComparison.CurrentCultureIgnoreCase) ||
                t.Notes.Contains(query, StringComparison.CurrentCultureIgnoreCase) ||
                t.Category.Contains(query, StringComparison.CurrentCultureIgnoreCase));
        }

        IOrderedEnumerable<SomniaTaskEntity> ordered = SortOption switch
        {
            TaskSortOption.DueDate => scoped
                .OrderBy(t => t.DueAt ?? DateTime.MaxValue)
                .ThenByDescending(t => t.IsTopPriority)
                .ThenBy(t => t.Id),
            TaskSortOption.Alphabetical => scoped
                .OrderBy(t => t.Title, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(t => t.Id),
            TaskSortOption.NewestFirst => scoped
                .OrderByDescending(t => t.CreatedAt)
                .ThenByDescending(t => t.Id),
            _ => scoped
                .OrderByDescending(t => t.IsTopPriority)
                .ThenByDescending(t => t.Priority)
                .ThenBy(t => t.DueAt ?? DateTime.MaxValue)
                .ThenBy(t => t.Id)
        };

        List<SomniaTaskEntity> list = ordered.ToList();
        PendingTaskItems = list.Where(t => !t.IsCompleted).Select(t => ToRowItem(t, today)).ToArray();
        CompletedTaskItems = list.Where(t => t.IsCompleted).Select(t => ToRowItem(t, today)).ToArray();

        ActivePendingCount = PendingTaskItems.Count;
        ActiveCompletedCount = CompletedTaskItems.Count;
        HasCompletedInActiveList = ActiveCompletedCount > 0;
        IsActiveListEmpty = ActivePendingCount == 0 && ActiveCompletedCount == 0;
    }

    private TaskRowItem ToRowItem(SomniaTaskEntity task, DateOnly today)
    {
        string dueDisplay = string.Empty;
        bool isOverdue = false;
        if (task.DueAt is DateTime dueAt)
        {
            DateOnly dueDate = DateOnly.FromDateTime(dueAt);
            isOverdue = !task.IsCompleted && dueDate < today;
            dueDisplay = dueDate == today
                ? "Bugün"
                : dueDate == today.AddDays(1)
                    ? "Yarın"
                    : dueDate == today.AddDays(-1)
                        ? "Dün"
                        : SomniaFormatters.FormatShortDate(dueDate);
        }

        return new TaskRowItem(
            task.Id,
            task.Title,
            task.Notes,
            task.Category,
            task.IsCompleted,
            task.IsTopPriority,
            task.DueAt,
            dueDisplay,
            isOverdue,
            IsSelected: EditingTaskId == task.Id);
    }

    private static bool IsInMyDay(SomniaTaskEntity task, DateOnly today)
    {
        if (task.DueAt is DateTime due)
        {
            return DateOnly.FromDateTime(due) <= today;
        }

        return DateOnly.FromDateTime(task.CreatedAt.ToLocalTime()) == today;
    }
}
