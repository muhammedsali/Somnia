using CommunityToolkit.Mvvm.ComponentModel;
using FluentFlyoutWPF.Somnia.Contracts;

namespace FluentFlyoutWPF.Somnia.ViewModels;

public partial class SomniaShellViewModel : ObservableObject
{
    private SomniaPageKey _currentPage = SomniaPageKey.Home;

    public SomniaPageKey CurrentPage
    {
        get => _currentPage;
        private set => SetProperty(ref _currentPage, value);
    }

    public void NavigateTo(SomniaPageKey page)
    {
        CurrentPage = page;
    }
}
