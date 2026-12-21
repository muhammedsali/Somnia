using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Services;

namespace FluentFlyoutWPF.Somnia.ViewModels;

public partial class OrbitViewModel(OrbitService orbitService) : ObservableObject
{
    [ObservableProperty]
    private OrbitOverview? orbit;

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        Orbit = await orbitService.GetOrbitAsync(cancellationToken);
    }

    [RelayCommand]
    private async Task RemoveModuleAsync(string moduleId)
    {
        await orbitService.SetInstalledAsync(moduleId, false);
        await LoadAsync();
    }
}
