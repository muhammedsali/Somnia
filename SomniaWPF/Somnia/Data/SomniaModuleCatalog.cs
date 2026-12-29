using SomniaWPF.Somnia.Contracts;
using SomniaWPF.Somnia.Data.Entities;

namespace SomniaWPF.Somnia.Data;

// Somnia modül tanım kaydı. // Somnia module definition descriptor.
public sealed record SomniaModuleDefinition(
    string Id,
    string DefaultName,
    string Description,
    string Category,
    string Icon,
    SomniaPageKey PageKey,
    bool DefaultInstalled,
    int? DefaultSlot);

// Somnia'nın çalışan tüm yerli modüllerinin tek doğruluk kaynağı. // Single source of truth for all working native Somnia modules.
public static class SomniaModuleCatalog
{
    public static IReadOnlyList<SomniaModuleDefinition> Definitions { get; } =
    [
        new("notes", "Notlar", "Notlarınızı, kontrol listelerinizi ve klasörlerinizi düzenleyin; Google Drive ile yedekleyin.", "Üretkenlik", "Notebook24", SomniaPageKey.Notes, true, 0),
        new("tasks", "Görevler", "Günlük görevlerinizi önceliklendirin, tamamlayın ve Google Tasks ile eşitleyin.", "Üretkenlik", "TaskListSquareLtr24", SomniaPageKey.Tasks, true, 1),
        new("calendar", "Takvim", "Etkinliklerinizi ve haftalık rutinlerinizi planlayın; Google Calendar ile senkronize edin.", "Planlama", "CalendarLtr24", SomniaPageKey.Calendar, true, 2),
        new("finance", "Finans", "Gelir, gider ve aylık bütçe limitlerinizi ₺ cinsinden takip edin.", "Kişisel Yaşam", "WalletCreditCard24", SomniaPageKey.Finance, true, 3),
        new("water", "Su Takibi", "Günlük su tüketiminizi, hedefinizi ve ardışık seri performansınızı izleyin.", "Sağlık", "Drop24", SomniaPageKey.Water, true, 4),
        new("prayer", "Ezan Vakitleri", "81 il için Diyanet uyumlu ezan vakitleri, tek tık 5 vakit namaz takibi, seri istatistikleri ve kaza defteri.", "Kişisel Yaşam", "WeatherMoon24", SomniaPageKey.PrayerTimes, true, 5),
        new("focus", "Odak / Pomodoro", "Pomodoro zamanlayıcısı ile derin çalışma seansları yürütün ve günlük odak sürenizi kaydedin.", "Üretkenlik", "Timer24", SomniaPageKey.Focus, false, null),
        new("habits", "Alışkanlık Takibi", "Günlük alışkanlıklarınızı işaretleyin, 7 günlük ritminizi ve seri rekorunuzu takip edin.", "Sağlık", "CheckmarkStarburst24", SomniaPageKey.Habits, false, null),
        new("quicklinks", "Hızlı Komutlar", "Sık kullandığınız klasör, uygulama ve web bağlantılarını tek tıkla başlatın.", "Araçlar", "Flash24", SomniaPageKey.QuickLinks, false, null)
    ];

    private static readonly Dictionary<string, SomniaModuleDefinition> DefinitionMap =
        Definitions.ToDictionary(definition => definition.Id, StringComparer.OrdinalIgnoreCase);

    // Modülün gerçek bir ekranı ve işlevi olup olmadığını doğrular. // Validates whether a module has a real working screen and service.
    public static bool IsAvailable(string moduleId) =>
        !string.IsNullOrWhiteSpace(moduleId) && DefinitionMap.ContainsKey(moduleId);

    // Modül kimliğinden tam tanımı getirir. // Retrieves the full module definition by module ID.
    public static SomniaModuleDefinition? Find(string moduleId) =>
        !string.IsNullOrWhiteSpace(moduleId) && DefinitionMap.TryGetValue(moduleId, out SomniaModuleDefinition? def)
            ? def
            : null;

    // Modül kimliğini hedef sayfa anahtarına dönüştürür. // Maps a module identifier to its target navigation page key.
    public static bool TryGetPageKey(string moduleId, out SomniaPageKey pageKey)
    {
        if (Find(moduleId) is { } definition)
        {
            pageKey = definition.PageKey;
            return true;
        }

        pageKey = default;
        return false;
    }

    // Modül kimliğine göre kategori metnini döndürür. // Returns the category display string for a module identifier.
    public static string GetCategory(string moduleId) =>
        Find(moduleId)?.Category ?? "Genel";

    // İlk kurulum veya güncelleme sırasında eklenecek varsayılan modül varlıklarını üretir. // Creates default module entities for seeding or migration sync.
    public static IReadOnlyList<OrbitModuleEntity> CreateDefaults() =>
        Definitions
            .Select(definition => new OrbitModuleEntity
            {
                Id = definition.Id,
                Name = definition.DefaultName,
                Description = definition.Description,
                Icon = definition.Icon,
                IsInstalled = definition.DefaultInstalled,
                OrbitSlot = definition.DefaultSlot
            })
            .ToArray();
}
