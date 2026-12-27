namespace FluentFlyoutWPF.Somnia.Contracts;

// Yeni alışkanlık oluşturma taslağı. // Draft for creating a new habit.
public sealed record HabitDraft(
    string Name,
    string Description = "",
    string Category = "Genel");

// Bir alışkanlığın belirli bir güne ait tamamlanma durumu. // Completion status of a habit on a specific date.
public sealed record HabitDayStatus(
    DateOnly Date,
    string DayLabel,
    bool IsCompleted);

// Tek bir alışkanlığın seri ve haftalık görünüm özeti. // Summary of a single habit including streak and weekly view.
public sealed record HabitSummary(
    int Id,
    string Name,
    string Description,
    string Category,
    bool IsCompletedToday,
    int CurrentStreak,
    IReadOnlyList<HabitDayStatus> LastSevenDays);

// Tüm alışkanlıkların günlük özeti. // Daily overview of all tracked habits.
public sealed record HabitsOverview(
    DateOnly Date,
    int TotalHabits,
    int CompletedToday,
    IReadOnlyList<HabitSummary> Habits);
