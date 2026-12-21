using CommunityToolkit.Mvvm.ComponentModel;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Services;

namespace FluentFlyoutWPF.Somnia.ViewModels;

public partial class ModuleCatalogViewModel(OrbitService orbitService) : ObservableObject
{
    [ObservableProperty]
    private IReadOnlyList<OrbitCatalogItem> modules = [];

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        Modules = await orbitService.GetCatalogAsync(cancellationToken);
    }
}
