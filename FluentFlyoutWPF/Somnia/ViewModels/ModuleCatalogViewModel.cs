using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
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
        InstallModuleCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanInstallModule))]
    private async Task InstallModuleAsync(string moduleId)
    {
        if (!CanInstallModule(moduleId))
        {
            return;
        }

        await orbitService.SetInstalledAsync(moduleId, true);
        await LoadAsync();
    }

    private bool CanInstallModule(string moduleId) =>
        Modules.Any(module => module.Id == moduleId && module.IsAvailable && !module.IsInstalled);
}
