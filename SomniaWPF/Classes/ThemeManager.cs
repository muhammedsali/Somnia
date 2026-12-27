// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using SomniaWPF.Classes.Settings;
using SomniaWPF.Somnia.Theming;
using MicaWPF.Core.Enums;
using MicaWPF.Core.Services;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Wpf.Ui.Appearance;
using Wpf.Ui.Tray.Controls;

namespace SomniaWPF.Classes;

// Uygulamanın 3 tema modunu (RGB Dalga, Beyaz, Siyah) ve cam yüzey fırçalarını yönetir.
// Manages the application's three theme modes (RGB Wave, Light, Dark) and surface resources.
internal static class ThemeManager
{
    // Aktif tema değiştiğinde tüm açık pencerelerin arka plan bileşenlerini bilgilendirir.
    // Notifies all open window backdrop components when the active theme changes.
    public static event Action<SomniaThemeMode>? ThemeChanged;

    public static SomniaThemeMode CurrentMode =>
        SomniaThemeModeHelper.Normalize(SettingsManager.Current.AppTheme);

    // Kaydedilmiş temayı uygulama açılışında uygular.
    // Applies the theme saved in user settings at application startup.
    public static void ApplySavedTheme()
    {
        ApplyTheme(SettingsManager.Current.AppTheme);
        UpdateTrayIcon();
        UpdateTaskbarWidget();
    }

    // Seçilen temayı uygular, ayarlara kaydeder ve ilgili pencereleri yeniler.
    // Applies the selected theme, persists it to settings, and refreshes dependent windows.
    public static void ApplyAndSaveTheme(int theme)
    {
        int normalized = (int)SomniaThemeModeHelper.Normalize(theme);
        ApplyTheme(normalized);
        SettingsManager.Current.AppTheme = normalized;
        SettingsManager.SaveSettings();

        if (SettingsManager.Current.MediaFlyoutAcrylicWindowEnabled && Application.Current.MainWindow is not null)
        {
            WindowBlurHelper.EnableBlur(Application.Current.MainWindow);
        }

        UpdateTaskbarWidget();
    }

    // 0: RGB Dalga (Hareketli), 1: Beyaz (Açık), 2: Siyah (Koyu) temasını uygular.
    // Applies theme mode: 0 = RGB Wave (Animated), 1 = Light (White), 2 = Dark (Black).
    private static void ApplyTheme(int theme)
    {
        SomniaThemeMode mode = SomniaThemeModeHelper.Normalize(theme);
        UnWatchThemeChanges();

        ApplicationTheme targetWpfTheme = mode == SomniaThemeMode.Light
            ? ApplicationTheme.Light
            : ApplicationTheme.Dark;
        WindowsTheme targetMicaTheme = mode == SomniaThemeMode.Light
            ? WindowsTheme.Light
            : WindowsTheme.Dark;

        // Zaten aynı açık/koyu tabandaysa WPF-UI tema sözlüğünü gereksiz yere yeniden yükleme (sıfır titreme).
        // Avoid redundant WPF-UI theme dictionary reloads when staying on the same light/dark base (zero flicker).
        if (ApplicationThemeManager.GetAppTheme() != targetWpfTheme)
        {
            // Önce MicaWPF, ardından WPF-UI temasını uygula ki WPF-UI fırçaları öncelikli kalsın.
            // Apply MicaWPF first, then WPF-UI so WPF-UI theme brushes take precedence.
            MicaWPFServiceUtility.ThemeService.ChangeTheme(targetMicaTheme);
            ApplicationThemeManager.Apply(targetWpfTheme);
            MicaWPFServiceUtility.AccentColorService.RefreshAccentsColors();
        }

        ApplySomniaSurfaceResources(mode);
        ThemeChanged?.Invoke(mode);
    }

    // Her 3 tema için metin, kart, kenarlık ve hero yüzey fırçalarını yüksek kontrastla günceller.
    // Updates text, card, border, and hero surface brushes with WCAG-compliant contrast for all three themes.
    private static void ApplySomniaSurfaceResources(SomniaThemeMode mode)
    {
        ResourceDictionary? resources = Application.Current?.Resources;
        if (resources is null)
        {
            return;
        }

        switch (mode)
        {
            case SomniaThemeMode.Light:
                resources["ApplicationBackgroundBrush"] = CreateFrozenSolidBrush(0xFF, 0xF5, 0xF7, 0xFB);
                resources["TextFillColorPrimary"] = Color.FromArgb(0xFF, 0x0F, 0x17, 0x2A);
                resources["TextFillColorSecondary"] = Color.FromArgb(0xFF, 0x47, 0x55, 0x69);
                resources["TextFillColorTertiary"] = Color.FromArgb(0xFF, 0x64, 0x74, 0x8B);
                resources["TextFillColorPrimaryBrush"] = CreateFrozenSolidBrush(0xFF, 0x0F, 0x17, 0x2A);
                resources["TextFillColorSecondaryBrush"] = CreateFrozenSolidBrush(0xFF, 0x47, 0x55, 0x69);
                resources["TextFillColorTertiaryBrush"] = CreateFrozenSolidBrush(0xFF, 0x64, 0x74, 0x8B);
                resources["CardStrokeColorDefaultBrush"] = CreateFrozenSolidBrush(0x24, 0x0F, 0x17, 0x2A);
                resources["ControlStrokeColorDefaultBrush"] = CreateFrozenSolidBrush(0x28, 0x0F, 0x17, 0x2A);
                resources["CardBackgroundFillColorDefaultBrush"] = CreateFrozenSolidBrush(0xFA, 0xFF, 0xFF, 0xFF);
                resources["CardBackgroundFillColorSecondaryBrush"] = CreateFrozenSolidBrush(0xFF, 0xF1, 0xF5, 0xF9);
                resources["ControlFillColorDefaultBrush"] = CreateFrozenSolidBrush(0xFF, 0xFF, 0xFF, 0xFF);
                resources["ControlFillColorSecondaryBrush"] = CreateFrozenSolidBrush(0xFF, 0xE2, 0xE8, 0xF0);
                resources["SomniaHeroSurfaceBrush"] = CreateFrozenLinearGradient(
                    Color.FromArgb(0xFA, 0xFF, 0xFF, 0xFF),
                    Color.FromArgb(0xF5, 0xEE, 0xF4, 0xFF),
                    Color.FromArgb(0xF2, 0xF5, 0xF3, 0xFF));
                resources["SomniaHeroBorderBrush"] = CreateFrozenSolidBrush(0x30, 0x0F, 0x17, 0x2A);
                resources["SomniaMediaCardSurfaceBrush"] = CreateFrozenLinearGradient(
                    Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF),
                    Color.FromArgb(0xFF, 0xF1, 0xF5, 0xF9));
                break;

            case SomniaThemeMode.Dark:
                resources["ApplicationBackgroundBrush"] = CreateFrozenSolidBrush(0xFF, 0x0A, 0x0C, 0x10);
                resources["TextFillColorPrimary"] = Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF);
                resources["TextFillColorSecondary"] = Color.FromArgb(0xC8, 0xFF, 0xFF, 0xFF);
                resources["TextFillColorTertiary"] = Color.FromArgb(0x96, 0xFF, 0xFF, 0xFF);
                resources["TextFillColorPrimaryBrush"] = CreateFrozenSolidBrush(0xFF, 0xFF, 0xFF, 0xFF);
                resources["TextFillColorSecondaryBrush"] = CreateFrozenSolidBrush(0xC8, 0xFF, 0xFF, 0xFF);
                resources["TextFillColorTertiaryBrush"] = CreateFrozenSolidBrush(0x96, 0xFF, 0xFF, 0xFF);
                resources["CardStrokeColorDefaultBrush"] = CreateFrozenSolidBrush(0x22, 0xFF, 0xFF, 0xFF);
                resources["ControlStrokeColorDefaultBrush"] = CreateFrozenSolidBrush(0x26, 0xFF, 0xFF, 0xFF);
                resources["CardBackgroundFillColorDefaultBrush"] = CreateFrozenSolidBrush(0xFF, 0x14, 0x17, 0x20);
                resources["CardBackgroundFillColorSecondaryBrush"] = CreateFrozenSolidBrush(0xFF, 0x1B, 0x1F, 0x2B);
                resources["ControlFillColorDefaultBrush"] = CreateFrozenSolidBrush(0xFF, 0x1A, 0x1E, 0x28);
                resources["ControlFillColorSecondaryBrush"] = CreateFrozenSolidBrush(0xFF, 0x22, 0x27, 0x35);
                resources["SomniaHeroSurfaceBrush"] = CreateFrozenLinearGradient(
                    Color.FromArgb(0xFF, 0x14, 0x18, 0x22),
                    Color.FromArgb(0xFF, 0x11, 0x14, 0x1D),
                    Color.FromArgb(0xFF, 0x0F, 0x12, 0x1A));
                resources["SomniaHeroBorderBrush"] = CreateFrozenSolidBrush(0x26, 0xFF, 0xFF, 0xFF);
                resources["SomniaMediaCardSurfaceBrush"] = CreateFrozenLinearGradient(
                    Color.FromArgb(0xFF, 0x19, 0x1D, 0x28),
                    Color.FromArgb(0xFF, 0x15, 0x18, 0x22));
                break;

            default:
                // RGB Dalga: yarı saydam koyu cam kartlar sayesinde arkadan akan RGB dalga her sayfada görünür.
                // RGB Wave: translucent dark glass cards allow the animated RGB wave backdrop to glow through every page.
                resources["ApplicationBackgroundBrush"] = Brushes.Transparent;
                resources["TextFillColorPrimary"] = Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF);
                resources["TextFillColorSecondary"] = Color.FromArgb(0xCC, 0xFF, 0xFF, 0xFF);
                resources["TextFillColorTertiary"] = Color.FromArgb(0x9C, 0xFF, 0xFF, 0xFF);
                resources["TextFillColorPrimaryBrush"] = CreateFrozenSolidBrush(0xFF, 0xFF, 0xFF, 0xFF);
                resources["TextFillColorSecondaryBrush"] = CreateFrozenSolidBrush(0xCC, 0xFF, 0xFF, 0xFF);
                resources["TextFillColorTertiaryBrush"] = CreateFrozenSolidBrush(0x9C, 0xFF, 0xFF, 0xFF);
                resources["CardStrokeColorDefaultBrush"] = CreateFrozenSolidBrush(0x26, 0xFF, 0xFF, 0xFF);
                resources["ControlStrokeColorDefaultBrush"] = CreateFrozenSolidBrush(0x2A, 0xFF, 0xFF, 0xFF);
                resources["CardBackgroundFillColorDefaultBrush"] = CreateFrozenSolidBrush(0x88, 0x0F, 0x13, 0x22);
                resources["CardBackgroundFillColorSecondaryBrush"] = CreateFrozenSolidBrush(0xA0, 0x15, 0x1B, 0x2E);
                resources["ControlFillColorDefaultBrush"] = CreateFrozenSolidBrush(0x78, 0x13, 0x18, 0x29);
                resources["ControlFillColorSecondaryBrush"] = CreateFrozenSolidBrush(0x94, 0x1A, 0x21, 0x38);
                resources["SomniaHeroSurfaceBrush"] = CreateFrozenLinearGradient(
                    Color.FromArgb(0x52, 0x0A, 0x0F, 0x1E),
                    Color.FromArgb(0x3C, 0x11, 0x18, 0x2E),
                    Color.FromArgb(0x46, 0x0C, 0x12, 0x24));
                resources["SomniaHeroBorderBrush"] = CreateFrozenSolidBrush(0x4A, 0x7D, 0xD3, 0xFC);
                resources["SomniaMediaCardSurfaceBrush"] = CreateFrozenLinearGradient(
                    Color.FromArgb(0x88, 0x0B, 0x10, 0x20),
                    Color.FromArgb(0x78, 0x14, 0x1C, 0x33));
                break;
        }
    }

    private static SolidColorBrush CreateFrozenSolidBrush(byte a, byte r, byte g, byte b)
    {
        SolidColorBrush brush = new(Color.FromArgb(a, r, g, b));
        brush.Freeze();
        return brush;
    }

    private static LinearGradientBrush CreateFrozenLinearGradient(Color start, Color end)
    {
        LinearGradientBrush brush = new(start, end, new Point(0, 0), new Point(1, 1));
        brush.Freeze();
        return brush;
    }

    private static LinearGradientBrush CreateFrozenLinearGradient(Color start, Color middle, Color end)
    {
        LinearGradientBrush brush = new()
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 1)
        };
        brush.GradientStops.Add(new GradientStop(start, 0.0));
        brush.GradientStops.Add(new GradientStop(middle, 0.55));
        brush.GradientStops.Add(new GradientStop(end, 1.0));
        brush.Freeze();
        return brush;
    }

    private static void UnWatchThemeChanges()
    {
        if (Application.Current?.MainWindow is null || !Application.Current.MainWindow.IsLoaded)
        {
            return;
        }

        SystemThemeWatcher.UnWatch(Application.Current.MainWindow);
    }

    // Sistem tepsisi simgesini modern Somnia logosu ile günceller.
    // Updates the system tray icon to the modern Somnia logo.
    public static void UpdateTrayIcon()
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            if (Application.Current.MainWindow?.FindName("nIcon") is NotifyIcon nIcon)
            {
                Uri iconUri = new("pack://application:,,,/Resources/SomniaLogo.ico");
                nIcon.Icon = new BitmapImage(iconUri);
            }
        });
    }

    // Görev çubuğu aracının temasını güncel tema ile senkronize eder.
    // Synchronizes the taskbar widget appearance with the active theme.
    public static void UpdateTaskbarWidget()
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            if (Application.Current.MainWindow is not MainWindow mainWindow)
            {
                return;
            }

            mainWindow.taskbarWindow?.Widget?.ApplyWindowsTheme();
        });
    }
}
