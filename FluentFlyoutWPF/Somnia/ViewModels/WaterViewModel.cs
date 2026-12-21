using CommunityToolkit.Mvvm.ComponentModel;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Services;

namespace FluentFlyoutWPF.Somnia.ViewModels;

public partial class WaterViewModel(WaterService waterService) : ObservableObject
{
    [ObservableProperty]
    private WaterOverview? overview;

    [ObservableProperty]
    private string targetText = string.Empty;

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        Overview = await waterService.GetOverviewAsync(
            DateOnly.FromDateTime(DateTime.Now),
            cancellationToken);
        TargetText = Overview.TargetMl.ToString(System.Globalization.CultureInfo.CurrentCulture);
    }

    public async Task AddIntakeAsync(
        int amountMl,
        string label,
        CancellationToken cancellationToken = default)
    {
        await waterService.AddIntakeAsync(amountMl, label, DateTimeOffset.Now, cancellationToken);
        await LoadAsync(cancellationToken);
    }

    public async Task SetDailyGoalAsync(
        int targetMl,
        CancellationToken cancellationToken = default)
    {
        DateOnly today = DateOnly.FromDateTime(DateTime.Now);
        await waterService.SetDailyGoalAsync(today, targetMl, cancellationToken);
        await LoadAsync(cancellationToken);
    }
}
