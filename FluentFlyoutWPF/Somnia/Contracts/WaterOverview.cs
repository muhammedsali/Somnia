namespace FluentFlyoutWPF.Somnia.Contracts;

public sealed record WaterOverview(
    DateOnly Date,
    int TargetMl,
    int TotalMl,
    int RemainingMl,
    int StreakDays,
    bool GoalMet,
    IReadOnlyList<WaterIntakeOverview> Intakes,
    IReadOnlyList<WaterDayOverview> History);

public sealed record WaterIntakeOverview(
    Guid Id,
    int AmountMl,
    string Label,
    DateTimeOffset RecordedAt);

public sealed record WaterDayOverview(
    DateOnly Date,
    int TargetMl,
    int TotalMl,
    bool GoalMet);
