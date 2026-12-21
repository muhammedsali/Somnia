namespace FluentFlyoutWPF.Somnia.Contracts;

public sealed record NoteDraft
{
    public Guid? FolderId { get; init; }

    public string Title { get; init; } = string.Empty;

    public string Content { get; init; } = string.Empty;

    public string Tag { get; init; } = string.Empty;

    public string Color { get; init; } = string.Empty;

    public bool IsChecklist { get; init; }

    public IReadOnlyList<NoteChecklistItemDraft> ChecklistItems { get; init; } = [];
}

public sealed record NoteChecklistItemDraft
{
    public string Text { get; init; } = string.Empty;

    public bool IsChecked { get; init; }

    public int DisplayOrder { get; init; }
}
