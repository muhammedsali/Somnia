// Copyright (c) 2024-2026 The Somnia Authors
// SPDX-License-Identifier: GPL-3.0-or-later

using System.IO;
using System.Xml.Linq;
using SomniaWPF.Classes;
using SomniaWPF.Somnia.Theming;
using SomniaWPF.ViewModels;
using Xunit;

namespace Somnia.Tests.Somnia;

// Yeni 3 tema motoru, RGB dalga hesaplayıcı, premium kilitsizliği ve Türkçe yerelleştirme doğrulama testleri.
// Unit and verification tests for the 3-theme engine, RGB wave calculator, unlocked features, and Turkish localization.
public sealed class SomniaThemeAndSettingsTests
{
    [Fact]
    public void RgbWavePaletteCalculator_ProducesSmoothCyclicWaveAcrossPhases()
    {
        IRgbWavePaletteCalculator calculator = new RgbWavePaletteCalculator();

        RgbWaveFrame frame0 = calculator.ComputeFrame(0.0);
        RgbWaveFrame frame90 = calculator.ComputeFrame(90.0);
        RgbWaveFrame frame360 = calculator.ComputeFrame(360.0);
        RgbWaveFrame frameNegative = calculator.ComputeFrame(-90.0);
        RgbWaveFrame frame270 = calculator.ComputeFrame(270.0);

        Assert.Equal(frame0.Stop0, frame360.Stop0);
        Assert.Equal(frame0.Stop2, frame360.Stop2);
        Assert.Equal(frameNegative.Stop0, frame270.Stop0);
        Assert.NotEqual(frame0.Stop0, frame90.Stop0);
        Assert.NotEqual(frame0.Stop0, frame0.Stop2);
        Assert.NotEqual(frame0.Stop2, frame0.Stop4);
        Assert.InRange(frame0.GlowPrimaryX, 0.0, 1.0);
        Assert.InRange(frame0.GlowPrimaryY, 0.0, 1.0);
        Assert.InRange(frame0.GlowSecondaryX, 0.0, 1.0);
        Assert.InRange(frame0.GlowSecondaryY, 0.0, 1.0);
    }

    [Fact]
    public void ThemeModeHelper_NormalizesAndCyclesAllThreeThemes()
    {
        Assert.Equal(SomniaThemeMode.RgbWave, SomniaThemeModeHelper.Normalize(0));
        Assert.Equal(SomniaThemeMode.Light, SomniaThemeModeHelper.Normalize(1));
        Assert.Equal(SomniaThemeMode.Dark, SomniaThemeModeHelper.Normalize(2));
        Assert.Equal(SomniaThemeMode.RgbWave, SomniaThemeModeHelper.Normalize(99));

        Assert.Equal(SomniaThemeMode.Light, SomniaThemeModeHelper.GetNext(SomniaThemeMode.Dark));
        Assert.Equal(SomniaThemeMode.RgbWave, SomniaThemeModeHelper.GetNext(SomniaThemeMode.Light));
        Assert.Equal(SomniaThemeMode.Dark, SomniaThemeModeHelper.GetNext(SomniaThemeMode.RgbWave));
        Assert.True(SomniaThemeModeHelper.IsLightTheme(SomniaThemeMode.Light));
        Assert.False(SomniaThemeModeHelper.IsLightTheme(SomniaThemeMode.Dark));
        Assert.False(SomniaThemeModeHelper.IsLightTheme(SomniaThemeMode.RgbWave));
    }

    [Fact]
    public async Task AllCustomizationFeaturesAreUnlockedWithoutPremiumGate()
    {
        await LicenseManager.Instance.InitializeAsync();
        UserSettings settings = new();

        Assert.True(LicenseManager.Instance.IsPremiumUnlocked);
        Assert.True(settings.IsPremiumUnlocked);
    }

    [Fact]
    public void OrbitPage_DoesNotDisplayCommandCenterBadgeAndWindowsUseRgbWaveBackdrop()
    {
        string root = FindRepositoryRoot();
        string orbitXaml = File.ReadAllText(Path.Combine(root, "SomniaWPF", "Somnia", "Views", "Pages", "OrbitPage.xaml"));
        string somniaWindowXaml = File.ReadAllText(Path.Combine(root, "SomniaWPF", "Somnia", "Views", "SomniaWindow.xaml"));

        Assert.DoesNotContain("SOMNIA KOMUTA MERKEZİ", orbitXaml, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RgbWaveBackground", somniaWindowXaml, StringComparison.Ordinal);
        Assert.Contains("QuickThemeToggleButton", somniaWindowXaml, StringComparison.Ordinal);
        Assert.Contains("IsPaneToggleVisible=\"True\"", somniaWindowXaml, StringComparison.Ordinal);
        Assert.Contains("IsBackButtonVisible=\"Collapsed\"", somniaWindowXaml, StringComparison.Ordinal);
        Assert.Contains("TitleBarBackButton", somniaWindowXaml, StringComparison.Ordinal);
        Assert.DoesNotContain("PaneTitle=", somniaWindowXaml, StringComparison.Ordinal);
        Assert.Contains("NavigationViewItemSeparator", somniaWindowXaml, StringComparison.Ordinal);
    }

    [Fact]
    public void SettingsPages_RemovePremiumBadgesAppFilteringAndHardcodedEnglish()
    {
        string root = FindRepositoryRoot();
        string pagesDir = Path.Combine(root, "SomniaWPF", "Pages");

        string mediaPage = File.ReadAllText(Path.Combine(pagesDir, "MediaFlyoutPage.xaml"));
        string taskbarPage = File.ReadAllText(Path.Combine(pagesDir, "TaskbarWidgetPage.xaml"));
        string systemPage = File.ReadAllText(Path.Combine(pagesDir, "SystemPage.xaml"));

        foreach (string page in new[] { mediaPage, taskbarPage, systemPage })
        {
            Assert.DoesNotContain("AccentBadge", page, StringComparison.Ordinal);
            Assert.DoesNotContain("PremiumGitHubMessage", page, StringComparison.Ordinal);
            Assert.DoesNotContain("IsPremiumUnlocked", page, StringComparison.Ordinal);
            Assert.DoesNotContain("AppFilteringTitleCard", page, StringComparison.Ordinal);
        }

        Assert.DoesNotContain("Value=\" NEW \"", taskbarPage, StringComparison.Ordinal);
        Assert.DoesNotContain("Content=\"Bottom Line\"", taskbarPage, StringComparison.Ordinal);
        Assert.DoesNotContain("Content=\"Cover Progress\"", taskbarPage, StringComparison.Ordinal);
        Assert.Contains("AppThemeRgbWave", systemPage, StringComparison.Ordinal);
    }

    [Fact]
    public void TurkishDictionaryContainsEveryEnglishResourceKey()
    {
        string root = FindRepositoryRoot();
        string locDir = Path.Combine(root, "SomniaWPF", "Resources", "Localization");
        XName keyAttr = XName.Get("Key", "http://schemas.microsoft.com/winfx/2006/xaml");

        HashSet<string> englishKeys = XDocument.Load(Path.Combine(locDir, "Dictionary-en-US.xaml"))
            .Descendants()
            .Select(element => (string?)element.Attribute(keyAttr))
            .Where(key => !string.IsNullOrWhiteSpace(key))
            .Select(key => key!)
            .ToHashSet(StringComparer.Ordinal);

        HashSet<string> turkishKeys = XDocument.Load(Path.Combine(locDir, "Dictionary-tr.xaml"))
            .Descendants()
            .Select(element => (string?)element.Attribute(keyAttr))
            .Where(key => !string.IsNullOrWhiteSpace(key))
            .Select(key => key!)
            .ToHashSet(StringComparer.Ordinal);

        string[] missingInTurkish = englishKeys.Except(turkishKeys).OrderBy(k => k, StringComparer.Ordinal).ToArray();
        Assert.True(
            missingInTurkish.Length == 0,
            "Dictionary-tr.xaml is missing keys: " + string.Join(", ", missingInTurkish));
    }

    private static string FindRepositoryRoot()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Somnia.sln")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("Could not locate Somnia.sln from the test output directory.");
    }
}
