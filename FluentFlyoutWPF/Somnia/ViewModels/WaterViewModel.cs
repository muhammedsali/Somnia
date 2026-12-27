using CommunityToolkit.Mvvm.ComponentModel;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Services;

namespace FluentFlyoutWPF.Somnia.ViewModels;

// Su Takibi sayfası ViewModel'i: yüzde hesabı, hızlı ekleme, kayıt silme ve günlük hedef.
// Water Tracking page ViewModel with progress percentage, quick add, entry deletion, and daily goal.
public partial class WaterViewModel(WaterService waterService) : ObservableObject
{
    [ObservableProperty]
    private WaterOverview? overview;

    [ObservableProperty]
    private string targetText = string.Empty;

    [ObservableProperty]
    private double progressPercent;

    [ObservableProperty]
    private string progressPercentLabel = "%0";

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        Overview = await waterService.GetOverviewAsync(
            DateOnly.FromDateTime(DateTime.Now),
            cancellationToken);
        TargetText = Overview.TargetMl.ToString(SomniaFormatters.TurkishCulture);
        ProgressPercent = Overview.TargetMl > 0
            ? Math.Clamp(Math.Round((double)Overview.TotalMl * 100d / Overview.TargetMl, 0), 0, 100)
            : 0;
        ProgressPercentLabel = $"%{(int)ProgressPercent}";
    }

    public async Task AddIntakeAsync(
        int amountMl,
        string label,
        CancellationToken cancellationToken = default)
    {
        await waterService.AddIntakeAsync(amountMl, label, DateTimeOffset.Now, cancellationToken);
        await LoadAsync(cancellationToken);
    }

    public async Task DeleteIntakeAsync(
        Guid intakeId,
        CancellationToken cancellationToken = default)
    {
        await waterService.DeleteIntakeAsync(intakeId, cancellationToken);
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
