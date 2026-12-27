using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Services.Interfaces;

namespace FluentFlyoutWPF.Somnia.ViewModels;

// Hızlı Komutlar ve Bağlantılar modülü ViewModel'i. // Quick Commands and Links module ViewModel.
public partial class QuickLinksViewModel(IQuickLinksService quickLinksService) : ObservableObject
{
    [ObservableProperty]
    private IReadOnlyList<QuickLinkSummary> links = [];

    [ObservableProperty]
    private string newTitle = string.Empty;

    [ObservableProperty]
    private string newTarget = string.Empty;

    [ObservableProperty]
    private string newCategory = "Geliştirme";

    [ObservableProperty]
    private string newIcon = "Globe";

    [ObservableProperty]
    private string statusMessage = string.Empty;

    [ObservableProperty]
    private bool hasStatusMessage;

    [ObservableProperty]
    private bool isErrorStatus;

    public IReadOnlyList<string> CategoryOptions { get; } =
    [
        "Geliştirme",
        "Klasörler",
        "Web",
        "Uygulamalar",
        "Genel"
    ];

    public IReadOnlyList<string> IconOptions { get; } =
    [
        "Globe",
        "Folder",
        "Code",
        "Terminal",
        "QuickLinks"
    ];

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        Links = await quickLinksService.GetAllAsync(cancellationToken);
    }

    [RelayCommand]
    private async Task AddLinkAsync()
    {
        try
        {
            await quickLinksService.CreateAsync(new QuickLinkDraft(
                NewTitle,
                NewTarget,
                NewCategory,
                NewIcon));
            NewTitle = string.Empty;
            NewTarget = string.Empty;
            StatusMessage = "Kısayol eklendi.";
            IsErrorStatus = false;
            HasStatusMessage = true;
            await LoadAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            IsErrorStatus = true;
            HasStatusMessage = true;
        }
    }

    [RelayCommand]
    private void LaunchLink(string target)
    {
        try
        {
            quickLinksService.Launch(target);
            HasStatusMessage = false;
        }
        catch (Exception ex)
        {
            StatusMessage = $"Kısayol açılamadı: {ex.Message}";
            IsErrorStatus = true;
            HasStatusMessage = true;
        }
    }

    [RelayCommand]
    private async Task DeleteLinkAsync(int linkId)
    {
        await quickLinksService.DeleteAsync(linkId);
        await LoadAsync();
    }
}
