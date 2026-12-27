using FluentFlyoutWPF.Somnia.Contracts;

namespace FluentFlyoutWPF.Somnia.Services.Interfaces;

// Odak / Pomodoro oturumları için servis sözleşmesi. // Service contract for Focus / Pomodoro sessions.
public interface IFocusService
{
    Task<FocusOverview> GetOverviewAsync(DateOnly date, CancellationToken cancellationToken = default);

    Task<int> RecordSessionAsync(FocusSessionDraft draft, CancellationToken cancellationToken = default);

    Task DeleteSessionAsync(int sessionId, CancellationToken cancellationToken = default);
}
