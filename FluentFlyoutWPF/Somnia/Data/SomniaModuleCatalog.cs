using FluentFlyoutWPF.Somnia.Data.Entities;

namespace FluentFlyoutWPF.Somnia.Data;

public static class SomniaModuleCatalog
{
    public static bool IsAvailable(string moduleId) =>
        moduleId is "notes" or "finance" or "water" or "tasks" or "calendar";

    public static IReadOnlyList<OrbitModuleEntity> CreateDefaults() =>
    [
        new() { Id = "notes", Name = "Notes", Description = "Capture and organize notes.", Icon = "Note", IsInstalled = true, OrbitSlot = 0 },
        new() { Id = "finance", Name = "Finance", Description = "Track income, expenses, and budgets.", Icon = "Wallet", IsInstalled = true, OrbitSlot = 1 },
        new() { Id = "water", Name = "Water", Description = "Track daily water intake.", Icon = "Water", IsInstalled = true, OrbitSlot = 2 },
        new() { Id = "tasks", Name = "Tasks", Description = "Plan and prioritize tasks.", Icon = "Checkmark", IsInstalled = true, OrbitSlot = 3 },
        new() { Id = "calendar", Name = "Calendar", Description = "Plan events and routines.", Icon = "Calendar", IsInstalled = true, OrbitSlot = 4 },
        new() { Id = "focus", Name = "Focus", Description = "Keep attention on what matters.", Icon = "Target", IsInstalled = false },
        new() { Id = "habits", Name = "Habits", Description = "Build consistent daily habits.", Icon = "Repeat", IsInstalled = false },
        new() { Id = "journal", Name = "Journal", Description = "Keep a personal journal.", Icon = "Book", IsInstalled = false },
        new() { Id = "health", Name = "Health", Description = "Keep health information organized.", Icon = "Heart", IsInstalled = false },
        new() { Id = "sleep", Name = "Sleep", Description = "Review and improve sleep routines.", Icon = "WeatherMoon", IsInstalled = false },
        new() { Id = "goals", Name = "Goals", Description = "Set and review personal goals.", Icon = "Flag", IsInstalled = false },
        new() { Id = "routines", Name = "Routines", Description = "Organize repeatable routines.", Icon = "CalendarRepeat", IsInstalled = false },
        new() { Id = "reading", Name = "Reading", Description = "Track books and reading.", Icon = "ReadingList", IsInstalled = false },
        new() { Id = "shopping", Name = "Shopping", Description = "Keep shopping lists in one place.", Icon = "Cart", IsInstalled = false }
    ];
}
