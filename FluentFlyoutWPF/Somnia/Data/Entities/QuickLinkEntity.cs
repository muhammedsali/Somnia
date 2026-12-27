namespace FluentFlyoutWPF.Somnia.Data.Entities;

// Hızlı erişim komutları, klasörler ve bağlantılar için varlık. // Entity for quick launch shortcuts, folders, and web links.
public sealed class QuickLinkEntity
{
    public int Id { get; set; }

    // Kısayol başlığı. // Shortcut title.
    public string Title { get; set; } = string.Empty;

    // Hedef URL, klasör veya uygulama yolu. // Target URL, folder path, or executable path.
    public string Target { get; set; } = string.Empty;

    // Kısayol kategorisi. // Shortcut category.
    public string Category { get; set; } = "Genel";

    // Görüntülenecek sembol adı. // Symbol icon name to display.
    public string Icon { get; set; } = "Link";

    // Sıralama değeri. // Display ordering value.
    public int DisplayOrder { get; set; }

    // Oluşturulma zamanı (UTC). // Creation timestamp (UTC).
    public DateTime CreatedAt { get; set; }
}
