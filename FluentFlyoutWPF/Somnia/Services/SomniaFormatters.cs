using System.Globalization;
using FluentFlyoutWPF.Somnia.Data;

namespace FluentFlyoutWPF.Somnia.Services;

// Tüm Somnia ekranlarında tutarlı Türkçe (tr-TR) para birimi, tarih ve Jarvis metin biçimlendirme yardımcıları.
// Consistent Turkish (tr-TR) currency, date, and Jarvis briefing formatting helpers across all Somnia views.
public static class SomniaFormatters
{
    public static readonly CultureInfo TurkishCulture = CultureInfo.GetCultureInfo("tr-TR");

    // Para birimini her zaman ₺ (tr-TR) olarak biçimlendirir; kuruş yoksa sade gösterir.
    // Formats currency always in ₺ (tr-TR); shows compact form when fractional part is zero.
    public static string FormatCurrency(decimal amount, bool compact = false)
    {
        if (compact && decimal.Truncate(amount) == amount)
        {
            string sign = amount < 0 ? "-" : string.Empty;
            return $"{sign}₺{Math.Abs(amount).ToString("N0", TurkishCulture)}";
        }

        string negative = amount < 0 ? "-" : string.Empty;
        return $"{negative}₺{Math.Abs(amount).ToString("N2", TurkishCulture)}";
    }

    // Tarihi kısa Türkçe biçimde gösterir (ör. 27 Ara 2026). // Formats a date in short Turkish format (e.g. 27 Ara 2026).
    public static string FormatShortDate(DateOnly date) =>
        date.ToString("d MMM yyyy", TurkishCulture);

    public static string FormatShortDate(DateTime dateTime) =>
        dateTime.ToString("d MMM yyyy", TurkishCulture);

    // Tarihi sayısal Türkçe biçimde gösterir (ör. 27.12.2026). // Formats a date in numeric Turkish format (e.g. 27.12.2026).
    public static string FormatNumericDate(DateOnly date) =>
        date.ToString("dd.MM.yyyy", TurkishCulture);

    public static string FormatNumericDate(DateTime dateTime) =>
        dateTime.ToString("dd.MM.yyyy", TurkishCulture);

    // Tarih ve saati Türkçe biçimde gösterir (ör. 27 Ara 2026 15:30). // Formats date and time in Turkish (e.g. 27 Ara 2026 15:30).
    public static string FormatDateTime(DateTime dateTime) =>
        dateTime.ToString("d MMM yyyy HH:mm", TurkishCulture);

    public static string FormatDateTime(DateTimeOffset dateTime) =>
        dateTime.ToLocalTime().ToString("d MMM yyyy HH:mm", TurkishCulture);

    // Saati 24 saat biçiminde gösterir (ör. 15:30). // Formats time in 24-hour format (e.g. 15:30).
    public static string FormatTime(DateTimeOffset dateTime) =>
        dateTime.ToLocalTime().ToString("HH:mm", TurkishCulture);

    public static string FormatTime(DateTime dateTime) =>
        dateTime.ToString("HH:mm", TurkishCulture);

    // Ay ve yılı Türkçe tam adıyla gösterir (ör. Aralık 2026). // Formats month and year with full Turkish month name (e.g. Aralık 2026).
    public static string FormatMonthYear(int year, int month)
    {
        DateTime date = new(year, month, 1);
        string text = date.ToString("MMMM yyyy", TurkishCulture);
        return char.ToUpper(text[0], TurkishCulture) + text[1..];
    }

    // Tarih aralığını Türkçe biçimde gösterir (ör. 27 Ara 2026 – 2 Oca 2027). // Formats a date range in Turkish.
    public static string FormatDateRange(DateOnly start, DateOnly end) =>
        $"{FormatShortDate(start)} – {FormatShortDate(end)}";

    // Saat dilimine göre kişisel Jarvis selamlaması üretir. // Builds a personalized time-of-day Jarvis greeting.
    public static string BuildGreeting(DateTime localNow, string? userName = null)
    {
        string displayName = string.IsNullOrWhiteSpace(userName)
            ? SomniaDefaults.DefaultUserName
            : userName.Trim();
        int hour = localNow.Hour;
        string salutation = hour switch
        {
            >= 5 and < 12 => "Günaydın",
            >= 12 and < 18 => "İyi günler",
            >= 18 and < 22 => "İyi akşamlar",
            _ => "İyi geceler"
        };

        return $"{salutation}, {displayName}";
    }

    // Veritabanı verilerinden canlı Jarvis günlük özet cümlesini üretir. // Generates a live Jarvis daily briefing sentence from real SQLite data.
    public static string BuildDailyBriefing(
        DateTime localNow,
        int pendingTasks,
        int todayEvents,
        int waterIntakeMl,
        int waterTargetMl)
    {
        string dateLabel = localNow.ToString("d MMMM dddd", TurkishCulture);
        int waterPercent = waterTargetMl > 0
            ? (int)Math.Clamp(Math.Round((double)waterIntakeMl * 100d / waterTargetMl), 0, 100)
            : 0;
        int remainingWaterPercent = Math.Max(0, 100 - waterPercent);

        string tasksPart = pendingTasks > 0
            ? $"bekleyen {pendingTasks} görevin"
            : "bekleyen görevin yok";

        string eventsPart = todayEvents > 0
            ? $"{todayEvents} etkinliğin"
            : "planlı etkinliğin yok";

        string waterPart = waterPercent >= 100
            ? "günlük su hedefine ulaştın"
            : $"günlük su hedefinin %{remainingWaterPercent}'i seni bekliyor";

        if (pendingTasks == 0 && todayEvents == 0)
        {
            return waterPercent >= 100
                ? $"{dateLabel} — Bugün bekleyen görevin ve etkinliğin yok; günlük su hedefine ulaştın."
                : $"{dateLabel} — Bugün takvimin sakin ve bekleyen görevin yok; {waterPart}.";
        }

        if (pendingTasks > 0 && todayEvents > 0)
        {
            return waterPercent >= 100
                ? $"{dateLabel} — Bugün {tasksPart}, {eventsPart} var ve {waterPart}."
                : $"{dateLabel} — Bugün {tasksPart}, {eventsPart} ve {waterPart}.";
        }

        string activeItem = pendingTasks > 0 ? tasksPart : $"bugün {eventsPart}";
        return waterPercent >= 100
            ? $"{dateLabel} — Bugün {activeItem} var ve {waterPart}."
            : $"{dateLabel} — Bugün {activeItem} ve {waterPart}.";
    }
}
