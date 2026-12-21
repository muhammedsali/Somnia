namespace FluentFlyoutWPF.Somnia.Data.Entities;

public sealed class NoteFolderEntity
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public int DisplayOrder { get; set; }

    public ICollection<NoteEntity> Notes { get; set; } = new List<NoteEntity>();
}
