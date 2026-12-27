namespace FluentFlyoutWPF.Somnia.Contracts;

// Yeni hızlı komut / bağlantı taslağı. // Draft for creating a new quick command / link.
public sealed record QuickLinkDraft(
    string Title,
    string Target,
    string Category = "Genel",
    string Icon = "Link");

// Kayıtlı hızlı komut / bağlantı özeti. // Summary of a saved quick command / link.
public sealed record QuickLinkSummary(
    int Id,
    string Title,
    string Target,
    string Category,
    string Icon,
    int DisplayOrder);
