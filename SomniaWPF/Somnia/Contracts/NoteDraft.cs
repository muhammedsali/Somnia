namespace SomniaWPF.Somnia.Contracts;

public sealed record NoteDraft
{
    public Guid? FolderId { get; init; }

    public string Title { get; init; } = string.Empty;

    public string Content { get; init; } = string.Empty;

    public string Tag { get; init; } = string.Empty;

    public string Color { get; init; } = string.Empty;

    // Oluşturma, güncelleme veya Geri Al sırasında sabitleme ve arşiv durumunu korur (null ise mevcut değer korunur).
    // Optional pin and archive flags on create, update, or undo restore (null preserves existing value on update).
    public bool? IsPinned { get; init; }

    public bool? IsArchived { get; init; }

    public bool IsChecklist { get; init; }

    public IReadOnlyList<NoteChecklistItemDraft> ChecklistItems { get; init; } = [];
}

public sealed record NoteChecklistItemDraft
{
    public string Text { get; init; } = string.Empty;

    public bool IsChecked { get; init; }

    public int DisplayOrder { get; init; }
}
