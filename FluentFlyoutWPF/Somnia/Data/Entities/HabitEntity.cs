namespace FluentFlyoutWPF.Somnia.Data.Entities;

// Günlük alışkanlık tanımını saklayan varlık. // Entity storing a daily habit definition.
public sealed class HabitEntity
{
    public int Id { get; set; }

    // Alışkanlık adı. // Habit name.
    public string Name { get; set; } = string.Empty;

    // Alışkanlık açıklaması. // Habit description.
    public string Description { get; set; } = string.Empty;

    // Alışkanlık kategorisi (Sağlık, Gelişim vb.). // Habit category (Health, Growth, etc.).
    public string Category { get; set; } = "Genel";

    // Oluşturulma zamanı (UTC). // Creation timestamp (UTC).
    public DateTime CreatedAt { get; set; }

    // Alışkanlığın günlük tamamlanma kayıtları. // Daily completion log records for this habit.
    public ICollection<HabitLogEntity> Logs { get; set; } = new List<HabitLogEntity>();
}
