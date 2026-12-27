using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Services.Interfaces;

namespace FluentFlyoutWPF.Somnia.ViewModels;

// Alışkanlık Takibi modülü ViewModel'i. // Habits Tracking module ViewModel.
public partial class HabitsViewModel(IHabitsService habitsService) : ObservableObject
{
    [ObservableProperty]
    private HabitsOverview? overview;

    [ObservableProperty]
    private string newHabitName = string.Empty;

    [ObservableProperty]
    private string newHabitDescription = string.Empty;

    [ObservableProperty]
    private string newHabitCategory = "Sağlık";

    [ObservableProperty]
    private double completionPercent;

    [ObservableProperty]
    private string statusMessage = string.Empty;

    [ObservableProperty]
    private bool hasStatusMessage;

    public IReadOnlyList<string> CategoryOptions { get; } =
    [
        "Sağlık",
        "Üretkenlik",
        "Gelişim",
        "Spor",
        "Genel"
    ];

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        Overview = await habitsService.GetOverviewAsync(DateOnly.FromDateTime(DateTime.Now), cancellationToken);
        CompletionPercent = Overview.TotalHabits > 0
            ? Math.Round((double)Overview.CompletedToday * 100d / Overview.TotalHabits, 0)
            : 0;
    }

    [RelayCommand]
    private async Task AddHabitAsync()
    {
        if (string.IsNullOrWhiteSpace(NewHabitName))
        {
            StatusMessage = "Lütfen bir alışkanlık adı girin.";
            HasStatusMessage = true;
            return;
        }

        await habitsService.CreateHabitAsync(new HabitDraft(
            NewHabitName,
            NewHabitDescription,
            NewHabitCategory));
        NewHabitName = string.Empty;
        NewHabitDescription = string.Empty;
        HasStatusMessage = false;
        await LoadAsync();
    }

    [RelayCommand]
    private async Task ToggleTodayAsync(int habitId)
    {
        await habitsService.ToggleCompletionAsync(habitId, DateOnly.FromDateTime(DateTime.Now));
        await LoadAsync();
    }

    [RelayCommand]
    private async Task DeleteHabitAsync(int habitId)
    {
        await habitsService.DeleteHabitAsync(habitId);
        await LoadAsync();
    }
}
