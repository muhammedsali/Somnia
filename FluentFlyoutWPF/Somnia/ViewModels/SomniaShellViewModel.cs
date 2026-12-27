using CommunityToolkit.Mvvm.ComponentModel;
using FluentFlyoutWPF.Somnia.Contracts;

namespace FluentFlyoutWPF.Somnia.ViewModels;

// Somnia ana pencere kabuğu ViewModel'i; aktif sayfayı ve kalıcı Veri/Google ViewModel'ini tutar.
// Somnia shell ViewModel holding active page key and persistent LocalData/Google ViewModel.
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
        LocalDataViewModel = new LocalDataViewModel(
            runtime.BackupService,
            runtime.GoogleAuthService,
            runtime.GoogleSyncCoordinator);
    }

    public void NavigateTo(SomniaPageKey page)
    {
        CurrentPage = page;
    }
}
