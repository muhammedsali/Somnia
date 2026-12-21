namespace FluentFlyoutWPF.Somnia.Contracts;

public sealed record OrbitModuleSummary(
    string Id,
    string Name,
    string Description,
    string Icon,
    int OrbitSlot);

public sealed record OrbitCatalogItem(
    string Id,
    string Name,
    string Description,
    string Icon,
    bool IsAvailable,
    bool IsInstalled);

public sealed record OrbitOverview(
    int MaxSlots,
    int UsedSlots,
    IReadOnlyList<OrbitModuleSummary> InstalledModules);
