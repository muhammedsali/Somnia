using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using SomniaWPF.Somnia.Contracts;
using SomniaWPF.Somnia.Services;
using Wpf.Ui.Controls;

namespace SomniaWPF.Somnia.Views.Converters;

// Para birimini her zaman ₺ (tr-TR) biçiminde gösteren XAML dönüştürücüsü. // XAML converter formatting currency strictly as ₺ (tr-TR).
public sealed class SomniaCurrencyConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object parameter, CultureInfo culture)
    {
        string mode = (parameter as string ?? string.Empty).ToLowerInvariant();
        if (value is null && mode == "nullable")
        {
            return null;
        }

        bool compact = mode == "compact";
        return value switch
        {
            decimal amount => SomniaFormatters.FormatCurrency(amount, compact),
            double d => SomniaFormatters.FormatCurrency((decimal)d, compact),
            int i => SomniaFormatters.FormatCurrency(i, compact),
            _ => "₺0,00"
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

// Tarih ve saat değerlerini Türkçe biçimlendiren XAML dönüştürücüsü. // XAML converter formatting dates and times in Turkish (tr-TR).
public sealed class SomniaDateConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        string mode = (parameter as string ?? "short").ToLowerInvariant();
        return value switch
        {
            DateOnly d => mode == "numeric"
                ? SomniaFormatters.FormatNumericDate(d)
                : SomniaFormatters.FormatShortDate(d),
            DateTime dt => mode switch
            {
                "numeric" => SomniaFormatters.FormatNumericDate(dt),
                "datetime" => SomniaFormatters.FormatDateTime(dt),
                "time" => SomniaFormatters.FormatTime(dt),
                _ => SomniaFormatters.FormatShortDate(dt)
            },
            DateTimeOffset dto => mode switch
            {
                "time" => SomniaFormatters.FormatTime(dto),
                "datetime" => SomniaFormatters.FormatDateTime(dto),
                "numeric" => SomniaFormatters.FormatNumericDate(dto.ToLocalTime().DateTime),
                _ => SomniaFormatters.FormatShortDate(dto.ToLocalTime().DateTime)
            },
            _ => string.Empty
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

// Modül kimliğine göre özgün WPF-UI SymbolRegular ikonu döndürür. // Resolves a distinct WPF-UI SymbolRegular icon for each module ID.
public sealed class SomniaModuleIconConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        string key = (value as string ?? string.Empty).Trim().ToLowerInvariant();
        return key switch
        {
            "notes" or "notebook24" => SymbolRegular.Notebook24,
            "tasks" or "tasklistsquareltr24" => SymbolRegular.TaskListSquareLtr24,
            "calendar" or "calendarltr24" => SymbolRegular.CalendarLtr24,
            "finance" or "walletcreditcard24" => SymbolRegular.WalletCreditCard24,
            "water" or "drop24" => SymbolRegular.Drop24,
            "focus" or "timer24" => SymbolRegular.Timer24,
            "habits" or "checkmarkstarburst24" => SymbolRegular.CheckmarkStarburst24,
            "quicklinks" or "flash24" => SymbolRegular.Flash24,
            "prayer" or "weathermoon24" => SymbolRegular.WeatherMoon24,
            "globe" => SymbolRegular.Globe24,
            "folder" => SymbolRegular.Folder24,
            "code" => SymbolRegular.Code24,
            "terminal" => SymbolRegular.WindowConsole20,
            _ => SymbolRegular.Apps24
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

// Modül kimliğine göre vurgu fırçasını ResourceDictionary'den çözer. // Resolves semantic accent brush for each module ID from resources.
public sealed class SomniaModuleAccentBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        string key = (value as string ?? string.Empty).Trim().ToLowerInvariant();
        string resourceKey = key switch
        {
            "notes" => "SomniaAccentNotesBrush",
            "tasks" => "SomniaAccentTasksBrush",
            "calendar" => "SomniaAccentCalendarBrush",
            "finance" => "SomniaAccentFinanceBrush",
            "water" => "SomniaAccentWaterBrush",
            "focus" => "SomniaAccentFocusBrush",
            "habits" => "SomniaAccentHabitsBrush",
            "quicklinks" => "SomniaAccentQuickLinksBrush",
            "prayer" => "SomniaAccentPrayerBrush",
            _ => "SomniaAccentCalendarBrush"
        };

        return Application.Current?.TryFindResource(resourceKey) as Brush ?? Brushes.DeepSkyBlue;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

// Modül kimliğine göre yarı saydam ikon rozet arka plan fırçasını çözer. // Resolves translucent icon badge tint brush for each module ID.
public sealed class SomniaModuleTintBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        string key = (value as string ?? string.Empty).Trim().ToLowerInvariant();
        string resourceKey = key switch
        {
            "notes" => "SomniaAccentNotesTintBrush",
            "tasks" => "SomniaAccentTasksTintBrush",
            "calendar" => "SomniaAccentCalendarTintBrush",
            "finance" => "SomniaAccentFinanceTintBrush",
            "water" => "SomniaAccentWaterTintBrush",
            "focus" => "SomniaAccentFocusTintBrush",
            "habits" => "SomniaAccentHabitsTintBrush",
            "quicklinks" => "SomniaAccentQuickLinksTintBrush",
            "prayer" => "SomniaAccentPrayerTintBrush",
            _ => "SomniaAccentCalendarTintBrush"
        };

        return Application.Current?.TryFindResource(resourceKey) as Brush ?? Brushes.Transparent;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

// Takvim etkinlik türünü Türkçe görünen etikete çevirir. // Converts calendar event type key into Turkish display label.
public sealed class SomniaEventTypeConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        (value as string ?? string.Empty) switch
        {
            "Meeting" => "Toplantı",
            "FocusBlock" => "Odak Bloğu",
            "Routine" => "Rutin",
            string other when !string.IsNullOrWhiteSpace(other) => other,
            _ => "Etkinlik"
        };

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

// Tekrarlama sıklığını Türkçe etikete çevirir. // Converts recurrence frequency into Turkish display text.
public sealed class SomniaRecurrenceConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is RecurrenceFrequency freq
            ? freq switch
            {
                RecurrenceFrequency.Daily => "Günlük rutin",
                RecurrenceFrequency.Weekly => "Haftalık rutin",
                _ => string.Empty
            }
            : string.Empty;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

// Bool değerini ters Visibility'ye çevirir (true -> Collapsed, false -> Visible). // Converts bool to inverted Visibility.
public sealed class SomniaBoolInverseVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is true ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

// Metin boş değilse Visible, boşsa Collapsed döndürür. // Returns Visible when string is non-empty, otherwise Collapsed.
public sealed class SomniaStringNotEmptyVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is string text && !string.IsNullOrWhiteSpace(text) ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

// Not kartları için isteğe bağlı renk kodunu güvenli SolidColorBrush'a çevirir. // Safely converts optional note hex color strings to a SolidColorBrush.
public sealed class SomniaHexColorBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (TryParseColor(value as string, out Color color))
        {
            SolidColorBrush brush = new(color);
            brush.Freeze();
            return brush;
        }

        // Varsayılan (renksiz) seçenek için nötr tema yüzeyi veya vurgu döndür.
        // Fallback to neutral theme stroke/surface when no custom color hex is set.
        if (string.Equals(parameter as string, "swatch", StringComparison.OrdinalIgnoreCase))
        {
            return Application.Current?.TryFindResource("ControlFillColorSecondaryBrush") as Brush ?? Brushes.SlateGray;
        }

        return Application.Current?.TryFindResource("ControlStrokeColorDefaultBrush") as Brush ?? Brushes.SlateGray;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;

    internal static bool TryParseColor(string? hex, out Color color)
    {
        if (!string.IsNullOrWhiteSpace(hex))
        {
            try
            {
                if (ColorConverter.ConvertFromString(hex.Trim()) is Color parsed)
                {
                    color = parsed;
                    return true;
                }
            }
            catch
            {
                // Geçersiz renk kodunu sessizce yok say. // Silently ignore invalid hex strings.
            }
        }

        color = default;
        return false;
    }
}

// Not kartının arka planı için renk kodundan yarı saydam zarif cam tonu üretir.
// Creates a subtle frosted translucent background wash from a note's hex color (falls back to default card brush).
public sealed class SomniaHexColorTintBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (SomniaHexColorBrushConverter.TryParseColor(value as string, out Color color))
        {
            SolidColorBrush tinted = new(Color.FromArgb(0x24, color.R, color.G, color.B));
            tinted.Freeze();
            return tinted;
        }

        return Application.Current?.TryFindResource("CardBackgroundFillColorDefaultBrush") as Brush ?? Brushes.Transparent;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

// Not kartının kenarlığı için renk kodundan uyumlu yarı saydam çerçeve fırçası üretir.
// Creates a matching translucent border brush from a note's hex color (falls back to default card stroke).
public sealed class SomniaHexColorBorderBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (SomniaHexColorBrushConverter.TryParseColor(value as string, out Color color))
        {
            SolidColorBrush border = new(Color.FromArgb(0x6E, color.R, color.G, color.B));
            border.Freeze();
            return border;
        }

        return Application.Current?.TryFindResource("CardStrokeColorDefaultBrush") as Brush ?? Brushes.Transparent;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}
