namespace FluentFlyoutWPF.Somnia.Data.Entities;

public sealed class NoteChecklistItemEntity
{
    public int Id { get; set; }

    public int NoteId { get; set; }

    public NoteEntity Note { get; set; } = null!;

    public string Text { get; set; } = string.Empty;

    public bool IsChecked { get; set; }

    public int DisplayOrder { get; set; }
}
