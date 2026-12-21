namespace FluentFlyoutWPF.Somnia.Contracts;

public sealed record NoteMetadataUpdate
{
    public bool? IsPinned { get; init; }

    public bool? IsArchived { get; init; }

    public string? Color { get; init; }

    public string? Tag { get; init; }

    public Guid? FolderId { get; init; }
}
