namespace FluentFlyoutWPF.Somnia.Contracts;

// Yeni odak/Pomodoro oturumu kaydetme taslağı. // Draft for saving a completed focus/Pomodoro session.
public sealed record FocusSessionDraft(
    string Title,
    int DurationMinutes,
    string SessionType = "Focus");

// Kaydedilmiş odak oturumu özeti. // Summary of a saved focus session.
public sealed record FocusSessionSummary(
    int Id,
    string Title,
    int DurationMinutes,
    string SessionType,
    DateTimeOffset CompletedAt);

// Günlük ve haftalık odaklanma özeti. // Daily and weekly focus overview.
public sealed record FocusOverview(
    int TodayMinutes,
    int TodaySessionCount,
    int WeeklyMinutes,
    IReadOnlyList<FocusSessionSummary> RecentSessions);
