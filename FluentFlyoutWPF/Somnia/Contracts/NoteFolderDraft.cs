namespace FluentFlyoutWPF.Somnia.Contracts;

public sealed record NoteFolderDraft
{
    public string Name { get; init; } = string.Empty;

    public int DisplayOrder { get; init; }
}
