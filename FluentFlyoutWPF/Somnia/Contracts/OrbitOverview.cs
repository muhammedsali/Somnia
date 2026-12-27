namespace FluentFlyoutWPF.Somnia.Contracts;

// Yüklü modül özeti. // Installed module summary.
public sealed record OrbitModuleSummary(
    string Id,
    string Name,
    string Description,
    string Icon,
    int OrbitSlot);

// Modül kataloğu öğesi; kategori bilgisini de içerir. // Module catalog item; also includes category information.
public sealed record OrbitCatalogItem(
    string Id,
    string Name,
    string Description,
    string Icon,
    bool IsAvailable,
    bool IsInstalled,
    string Category = "Genel");

// Ana sayfa modül yerleşimi genel bakışı. // Home page module slots overview.
public sealed record OrbitOverview(
    int MaxSlots,
    int UsedSlots,
    IReadOnlyList<OrbitModuleSummary> InstalledModules);
