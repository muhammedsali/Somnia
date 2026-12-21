using CommunityToolkit.Mvvm.ComponentModel;
using FluentFlyoutWPF.Somnia.Contracts;

namespace FluentFlyoutWPF.Somnia.ViewModels;

public partial class SomniaShellViewModel : ObservableObject
{
    private SomniaPageKey _currentPage = SomniaPageKey.Orbit;
    private LocalDataViewModel? _localDataViewModel;

    public SomniaPageKey CurrentPage
    {
        get => _currentPage;
        private set => SetProperty(ref _currentPage, value);
    }

    public LocalDataViewModel? LocalDataViewModel
    {
        get => _localDataViewModel;
        private set => SetProperty(ref _localDataViewModel, value);
    }

    public void AttachRuntime(SomniaRuntime runtime)
    {
        LocalDataViewModel = new LocalDataViewModel(runtime.BackupService);
    }

    public void NavigateTo(SomniaPageKey page)
    {
        CurrentPage = page;
    }
}
