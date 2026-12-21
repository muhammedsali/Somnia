using FluentFlyoutWPF.Somnia.Data.Entities;

namespace FluentFlyoutWPF.Somnia.Data;

public static class SomniaDefaults
{
    public const int MaxOrbitSlots = 8;

    public const int InitialWaterTargetMl = 2500;

    public static IReadOnlyList<BudgetCategoryEntity> CreateBudgetCategories() =>
    [
        new() { Name = "Housing", DisplayOrder = 0 },
        new() { Name = "Food", DisplayOrder = 1 },
        new() { Name = "Transportation", DisplayOrder = 2 },
        new() { Name = "Other", DisplayOrder = 3 }
    ];
}
