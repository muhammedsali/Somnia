namespace FluentFlyoutWPF.Somnia.Contracts;

public sealed record NotesWorkspace(
    IReadOnlyList<NoteFolderSummary> Folders,
    IReadOnlyList<NoteSummary> Notes);

public sealed record NoteFolderSummary(
    Guid Id,
    string Name,
    int DisplayOrder);

public sealed record NoteSummary(
    Guid Id,
    Guid FolderId,
    string Title,
    string Content,
    string Tag,
    string Color,
    bool IsPinned,
    bool IsArchived,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    IReadOnlyList<NoteChecklistItemSummary> ChecklistItems);

public sealed record NoteChecklistItemSummary(
    string Text,
    bool IsChecked,
    int DisplayOrder);
