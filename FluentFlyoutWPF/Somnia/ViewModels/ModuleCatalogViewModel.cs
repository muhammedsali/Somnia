using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Services;

namespace FluentFlyoutWPF.Somnia.ViewModels;

public partial class ModuleCatalogViewModel(OrbitService orbitService) : ObservableObject
{
    [ObservableProperty]
    private IReadOnlyList<OrbitCatalogItem> modules = [];

    [ObservableProperty]
    private bool isOrbitFull;

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        OrbitOverview orbit = await orbitService.GetOrbitAsync(cancellationToken);
        Modules = await orbitService.GetCatalogAsync(cancellationToken);
        IsOrbitFull = orbit.UsedSlots >= orbit.MaxSlots;
        InstallModuleCommand.NotifyCanExecuteChanged();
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
        }
        catch (InvalidOperationException)
        {
            await LoadAsync();
            return;
        }

        await LoadAsync();
    }

    private bool CanInstallModule(string moduleId) =>
        !IsOrbitFull &&
        Modules.Any(module => module.Id == moduleId && module.IsAvailable && !module.IsInstalled);
}
