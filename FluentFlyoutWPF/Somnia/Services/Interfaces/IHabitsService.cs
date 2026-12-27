using FluentFlyoutWPF.Somnia.Contracts;

namespace FluentFlyoutWPF.Somnia.Services.Interfaces;

// Alışkanlık takibi için servis sözleşmesi. // Service contract for daily habit tracking.
public interface IHabitsService
{
    Task<HabitsOverview> GetOverviewAsync(DateOnly date, CancellationToken cancellationToken = default);

    Task<int> CreateHabitAsync(HabitDraft draft, CancellationToken cancellationToken = default);

    Task ToggleCompletionAsync(int habitId, DateOnly date, CancellationToken cancellationToken = default);

    Task DeleteHabitAsync(int habitId, CancellationToken cancellationToken = default);
}
