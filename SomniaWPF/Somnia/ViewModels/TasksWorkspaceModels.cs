// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using Wpf.Ui.Controls;

namespace SomniaWPF.Somnia.ViewModels;

// Outlook To Do sol kenar çubuğu akıllı ve özel liste türleri.
// Outlook To Do sidebar smart and custom list categories.
public enum TaskSmartListKind
{
    MyDay = 0,
    Important = 1,
    Planned = 2,
    AllTasks = 3,
    Custom = 4
}

// Outlook To Do görünüm modu (Tablo veya Liste).
// Outlook To Do layout mode (Table or List).
public enum TaskViewLayoutMode
{
    Table = 0,
    List = 1
}

// Görev sıralama seçenekleri. // Task sorting options.
public enum TaskSortOption
{
    Importance = 0,
    DueDate = 1,
    Alphabetical = 2,
    NewestFirst = 3
}

// Sol kenar çubuğundaki akıllı veya özel liste satırı modeli.
// Sidebar navigation item representing a smart or custom task list.
public sealed record TaskSidebarListItem(
    TaskSmartListKind Kind,
    string Key,
    string Name,
    SymbolRegular IconSymbol,
    int PendingCount,
    bool IsSelected,
    bool IsCustom)
{
    public bool HasCount => PendingCount > 0;
}

// Outlook To Do tablo/liste satırı için tek bir görev öğesi görünüm modeli.
// Presentation model for a single task row inside the Outlook To Do table/list view.
public sealed record TaskRowItem(
    int Id,
    string Title,
    string Notes,
    string Category,
    bool IsCompleted,
    bool IsImportant,
    DateTime? DueAt,
    string DueDateDisplay,
    bool IsOverdue,
    bool IsSelected)
{
    public bool HasNotes => !string.IsNullOrWhiteSpace(Notes);

    public bool HasCategory => !string.IsNullOrWhiteSpace(Category);

    public bool HasDueDate => !string.IsNullOrWhiteSpace(DueDateDisplay);

    public string ToggleCompletedTooltip => IsCompleted
        ? "Tamamlanmadı olarak geri al"
        : "Tamamlandı olarak işaretle";

    public string ToggleImportantTooltip => IsImportant
        ? "Önemli işaretini kaldır"
        : "Önemli olarak işaretle";
}

// Sıralama seçim kutusu öğesi. // Sort option selector item.
public sealed record TaskSortChoice(TaskSortOption Option, string Label);
