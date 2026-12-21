namespace FluentFlyoutWPF.Somnia.Data.Entities;

public sealed class OrbitModuleEntity
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Icon { get; set; } = string.Empty;

    public bool IsInstalled { get; set; }

    public int? OrbitSlot { get; set; }
}
