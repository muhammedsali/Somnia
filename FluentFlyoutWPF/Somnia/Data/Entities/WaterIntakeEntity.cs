namespace FluentFlyoutWPF.Somnia.Data.Entities;

public sealed class WaterIntakeEntity
{
    public int Id { get; set; }

    public int AmountMl { get; set; }

    public string Label { get; set; } = string.Empty;

    public DateTime RecordedAt { get; set; }
}
