using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Data;
using FluentFlyoutWPF.Somnia.Services;

namespace FluentFlyoutWPF.Somnia.ViewModels;

// Modül Kataloğu ekranının ViewModel'i: filtreleme, arama, yükleme, kaldırma ve modülü tek tıkla açma.
// ViewModel for Module Catalog: filtering, search, installing, uninstalling, and one-click opening.
public partial class ModuleCatalogViewModel(OrbitService orbitService) : ObservableObject
{
    [ObservableProperty]
    private IReadOnlyList<OrbitCatalogItem> modules = [];

    [ObservableProperty]
    private IReadOnlyList<OrbitCatalogItem> filteredModules = [];

    [ObservableProperty]
    private bool isOrbitFull;

    [ObservableProperty]
    private int installedCount;

    [ObservableProperty]
    private int totalCount;

    [ObservableProperty]
    private string selectedFilter = "Tümü";

    [ObservableProperty]
    private string searchText = string.Empty;

    [ObservableProperty]
    private string statusMessage = string.Empty;

    [ObservableProperty]
    private bool hasStatusMessage;

    // Yüklü modüle tıklandığında ilgili sayfaya yönlendirme olayı. // Navigation event triggered when user clicks Open on an installed module.
    public event Action<SomniaPageKey>? NavigationRequested;

    public IReadOnlyList<string> FilterOptions { get; } =
    [
        "Tümü",
        "Yüklü",
        "Kullanılabilir",
        "Üretkenlik",
        "Planlama",
        "Sağlık",
        "Kişisel Yaşam",
        "Araçlar"
    ];

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        OrbitOverview orbit = await orbitService.GetOrbitAsync(cancellationToken);
        Modules = await orbitService.GetCatalogAsync(cancellationToken);
        IsOrbitFull = orbit.UsedSlots >= orbit.MaxSlots;
        InstalledCount = Modules.Count(module => module.IsInstalled);
        TotalCount = Modules.Count;
        ApplyFilter();
        InstallModuleCommand.NotifyCanExecuteChanged();
        UninstallModuleCommand.NotifyCanExecuteChanged();
        OpenModuleCommand.NotifyCanExecuteChanged();
    }

    partial void OnSelectedFilterChanged(string value) => ApplyFilter();

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    [RelayCommand]
    private void SelectFilter(string filter)
    {
        if (!string.IsNullOrWhiteSpace(filter))
        {
            SelectedFilter = filter;
        }
    }

    [RelayCommand(CanExecute = nameof(CanInstallModule))]
    private async Task InstallModuleAsync(string moduleId)
    {
        if (!CanInstallModule(moduleId))
        {
            return;
        }

        try
        {
            await orbitService.SetInstalledAsync(moduleId, true);
            string displayName = SomniaModuleCatalog.Find(moduleId)?.DefaultName ?? moduleId;
            StatusMessage = $"\"{displayName}\" modülü etkinleştirildi ve sol menüye eklendi.";
            HasStatusMessage = true;
        }
        catch (InvalidOperationException ex)
        {
            StatusMessage = ex.Message;
            HasStatusMessage = true;
        }

        await LoadAsync();
    }

    [RelayCommand(CanExecute = nameof(CanUninstallModule))]
    private async Task UninstallModuleAsync(string moduleId)
    {
        if (!CanUninstallModule(moduleId))
        {
            return;
        }

        await orbitService.SetInstalledAsync(moduleId, false);
        string displayName = SomniaModuleCatalog.Find(moduleId)?.DefaultName ?? moduleId;
        StatusMessage = $"\"{displayName}\" modülü devre dışı bırakıldı. Yerel verileriniz korundu.";
        HasStatusMessage = true;
        await LoadAsync();
    }

    [RelayCommand(CanExecute = nameof(CanOpenModule))]
    private void OpenModule(string moduleId)
    {
        if (SomniaModuleCatalog.TryGetPageKey(moduleId, out SomniaPageKey pageKey))
        {
            NavigationRequested?.Invoke(pageKey);
        }
    }

    private bool CanInstallModule(string moduleId) =>
        !IsOrbitFull &&
        Modules.Any(module => module.Id == moduleId && module.IsAvailable && !module.IsInstalled);

    private bool CanUninstallModule(string moduleId) =>
        Modules.Any(module => module.Id == moduleId && module.IsInstalled);

    private bool CanOpenModule(string moduleId) =>
        Modules.Any(module => module.Id == moduleId && module.IsInstalled) &&
        SomniaModuleCatalog.TryGetPageKey(moduleId, out _);

    private void ApplyFilter()
    {
        IEnumerable<OrbitCatalogItem> query = Modules;

        query = SelectedFilter switch
        {
            "Yüklü" => query.Where(module => module.IsInstalled),
            "Kullanılabilir" => query.Where(module => !module.IsInstalled),
            "Tümü" or "" => query,
            string category => query.Where(module =>
                string.Equals(module.Category, category, StringComparison.OrdinalIgnoreCase))
        };

        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            string term = SearchText.Trim();
            query = query.Where(module =>
                module.Name.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
                module.Description.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
                module.Category.Contains(term, StringComparison.CurrentCultureIgnoreCase));
        }

        FilteredModules = query.ToArray();
    }
}
