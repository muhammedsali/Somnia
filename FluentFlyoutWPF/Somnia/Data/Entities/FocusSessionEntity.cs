namespace FluentFlyoutWPF.Somnia.Data.Entities;

// Tamamlanan Pomodoro / odak oturumlarını saklayan varlık. // Entity storing completed Pomodoro / focus sessions.
public sealed class FocusSessionEntity
{
    public int Id { get; set; }

    // Oturum başlığı veya çalışma etiketi. // Session title or work label.
    public string Title { get; set; } = string.Empty;

    // Oturum süresi (dakika). // Session duration in minutes.
    public int DurationMinutes { get; set; }

    // Oturum türü (Focus, ShortBreak, LongBreak). // Session type (Focus, ShortBreak, LongBreak).
    public string SessionType { get; set; } = "Focus";

    // Tamamlanma zamanı (UTC). // Completion timestamp (UTC).
    public DateTime CompletedAt { get; set; }
}
