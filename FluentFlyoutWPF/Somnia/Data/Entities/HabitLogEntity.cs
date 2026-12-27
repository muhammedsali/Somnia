namespace FluentFlyoutWPF.Somnia.Data.Entities;

// Bir alışkanlığın belirli bir günde tamamlandığını gösteren kayıt. // Record indicating a habit was completed on a specific local date.
public sealed class HabitLogEntity
{
    public int Id { get; set; }

    public int HabitId { get; set; }

    public HabitEntity Habit { get; set; } = null!;

    // Yerel tamamlanma tarihi. // Local completion date.
    public DateOnly CompletedDate { get; set; }

    // İşaretlenme zamanı (UTC). // Timestamp when marked completed (UTC).
    public DateTime CompletedAt { get; set; }
}
