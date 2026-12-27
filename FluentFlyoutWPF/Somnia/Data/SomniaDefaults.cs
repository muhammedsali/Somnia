using FluentFlyoutWPF.Somnia.Data.Entities;

namespace FluentFlyoutWPF.Somnia.Data;

// Somnia varsayılan başlangıç sabitleri ve başlangıç bütçe kategorileri. // Somnia default constants and initial budget categories.
public static class SomniaDefaults
{
    public const int MaxOrbitSlots = 8;

    public const int InitialWaterTargetMl = 2500;

    public const string DefaultUserName = "Muhammed";

    public static IReadOnlyList<BudgetCategoryEntity> CreateBudgetCategories() =>
    [
        new() { Name = "Konut", DisplayOrder = 0 },
        new() { Name = "Yemek", DisplayOrder = 1 },
        new() { Name = "Ulaşım", DisplayOrder = 2 },
        new() { Name = "Diğer", DisplayOrder = 3 }
    ];
}
