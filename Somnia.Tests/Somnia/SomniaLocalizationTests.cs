using System.IO;
using System.Xml.Linq;
using Xunit;

namespace Somnia.Tests.Somnia;

public sealed class SomniaLocalizationTests
{
    private static readonly HashSet<string> InvariantSomniaKeys =
    [
        "SomniaWindowTitle",
        "SomniaOrbitTitle",
        "SomniaNavOrbit",
        "SomniaWaterUnitMl"
    ];

    private static readonly string[] RequiredSomniaKeys =
    [
        "SomniaWindowTitle",
        "SomniaNavOrbit",
        "SomniaOrbitNotesSummary",
        "SomniaOrbitFinanceSummary",
        "SomniaOrbitFinanceThisMonth",
        "SomniaOrbitWaterSummary",
        "SomniaOrbitTasksSummary",
        "SomniaOrbitCalendarSummary",
        "SomniaOrbitSummaryUnavailable",
        "SomniaWaterUnitMl",
        "SomniaOrbitNotesNavigation",
        "SomniaOrbitFinanceNavigation",
        "SomniaOrbitWaterNavigation",
        "SomniaOrbitTasksNavigation",
        "SomniaOrbitCalendarNavigation"
    ];

    [Fact]
    public void AllDictionariesContainSomniaKeys()
    {
        string localizationDirectory = Path.Combine(
            FindRepositoryRoot(),
            "SomniaWPF",
            "Resources",
            "Localization");
        string[] dictionaries = Directory.GetFiles(localizationDirectory, "Dictionary-*.xaml")
            .OrderBy(Path.GetFileName, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(29, dictionaries.Length);
        Dictionary<string, string> englishResources = ReadSomniaResources(
            Path.Combine(localizationDirectory, "Dictionary-en-US.xaml"));
        string[] expectedKeys = englishResources.Keys.Order(StringComparer.Ordinal).ToArray();

        Assert.All(RequiredSomniaKeys, key => Assert.Contains(key, expectedKeys));
        foreach (string dictionary in dictionaries)
        {
            Dictionary<string, string> resources = ReadSomniaResources(dictionary);
            Assert.Equal(expectedKeys, resources.Keys.Order(StringComparer.Ordinal));
            Assert.All(resources, entry => Assert.False(
                string.IsNullOrWhiteSpace(entry.Value),
                $"{Path.GetFileName(dictionary)} has an empty value for {entry.Key}."));
            Assert.All(RequiredSomniaKeys, key => Assert.False(
                string.IsNullOrWhiteSpace(resources[key]),
                $"{Path.GetFileName(dictionary)} is missing a value for {key}."));
        }
    }

    [Fact]
    public void NonEnglishDictionariesTranslateSomniaUiValues()
    {
        string localizationDirectory = Path.Combine(
            FindRepositoryRoot(),
            "SomniaWPF",
            "Resources",
            "Localization");
        Dictionary<string, string> englishResources = ReadSomniaResources(
            Path.Combine(localizationDirectory, "Dictionary-en-US.xaml"));

        foreach (string dictionary in Directory.GetFiles(localizationDirectory, "Dictionary-*.xaml")
                     .Where(path => !string.Equals(
                         Path.GetFileName(path),
                         "Dictionary-en-US.xaml",
                         StringComparison.Ordinal)))
        {
            Dictionary<string, string> resources = ReadSomniaResources(dictionary);
            foreach ((string key, string englishValue) in englishResources)
            {
                if (InvariantSomniaKeys.Contains(key))
                {
                    continue;
                }

                Assert.False(
                    string.Equals(englishValue, resources[key], StringComparison.Ordinal),
                    $"{Path.GetFileName(dictionary)} still uses the English fallback for {key}.");
            }
        }
    }

    [Fact]
    public void SomniaOpensOrbitWithoutTheLegacyHomeEntry()
    {
        string somniaDirectory = Path.Combine(
            FindRepositoryRoot(),
            "SomniaWPF",
            "Somnia",
            "Views");
        XDocument window = XDocument.Load(Path.Combine(somniaDirectory, "SomniaWindow.xaml"));
        string codeBehind = File.ReadAllText(Path.Combine(somniaDirectory, "SomniaWindow.xaml.cs"));

        Assert.DoesNotContain(
            window.Descendants(),
            element => ((string?)element.Attribute("Tag"))
                ?.Contains("SomniaPageKey.Home", StringComparison.Ordinal) == true);
        Assert.Contains("RootNavigation.Navigate(typeof(OrbitPage));", codeBehind, StringComparison.Ordinal);
        Assert.DoesNotContain("SomniaHomePage", codeBehind, StringComparison.Ordinal);
    }

    [Fact]
    public void SomniaNavigationItemsDeclareTargetPageTypes()
    {
        string somniaDirectory = Path.Combine(
            FindRepositoryRoot(),
            "SomniaWPF",
            "Somnia",
            "Views");
        XDocument window = XDocument.Load(Path.Combine(somniaDirectory, "SomniaWindow.xaml"));

        XElement[] menuItems = window
            .Descendants()
            .Where(element => element.Name.LocalName == "NavigationViewItem")
            .ToArray();

        Assert.Equal(15, menuItems.Length);
        foreach (XElement menuItem in menuItems)
        {
            Assert.False(
                string.IsNullOrWhiteSpace((string?)menuItem.Attribute("TargetPageType")),
                $"Missing TargetPageType for {(string?)menuItem.Attribute("Tag")}");
        }
    }

    [Fact]
    public void SomniaLogoAssetsExistAndAreReferenced()
    {
        string root = FindRepositoryRoot();
        string resources = Path.Combine(root, "SomniaWPF", "Resources");
        Assert.True(File.Exists(Path.Combine(resources, "SomniaLogo.ico")));
        Assert.True(File.Exists(Path.Combine(resources, "SomniaLogo.png")));

        string somniaWindow = File.ReadAllText(Path.Combine(
            root,
            "SomniaWPF",
            "Somnia",
            "Views",
            "SomniaWindow.xaml"));
        Assert.Contains("SomniaLogo.ico", somniaWindow, StringComparison.Ordinal);

        string themeManager = File.ReadAllText(Path.Combine(
            root,
            "SomniaWPF",
            "Classes",
            "ThemeManager.cs"));
        Assert.DoesNotContain("TrayIcons/Somnia", themeManager, StringComparison.Ordinal);
        Assert.DoesNotContain("Somnia2.ico", themeManager, StringComparison.Ordinal);
        Assert.Contains("SomniaLogo.ico", themeManager, StringComparison.Ordinal);

        string mainWindow = File.ReadAllText(Path.Combine(
            root,
            "SomniaWPF",
            "MainWindow.xaml"));
        Assert.Contains("TooltipText=\"Somnia\"", mainWindow, StringComparison.Ordinal);
    }

    [Fact]
    public void SomniaNavigationHasDirectMouseClickHandler()
    {
        string somniaDirectory = Path.Combine(
            FindRepositoryRoot(),
            "SomniaWPF",
            "Somnia",
            "Views");
        XDocument window = XDocument.Load(Path.Combine(somniaDirectory, "SomniaWindow.xaml"));
        string codeBehind = File.ReadAllText(Path.Combine(somniaDirectory, "SomniaWindow.xaml.cs"));

        XElement navigation = window
            .Descendants()
            .Single(element => element.Name.LocalName == "NavigationView");

        Assert.Equal(
            "SomniaNavigationView_PreviewMouseLeftButtonUp",
            (string?)navigation.Attribute("PreviewMouseLeftButtonUp"));
        Assert.Contains(
            "SomniaNavigationView_PreviewMouseLeftButtonUp",
            codeBehind,
            StringComparison.Ordinal);
        Assert.Contains(
            "GetPageType(page)",
            codeBehind,
            StringComparison.Ordinal);
    }

    [Fact]
    public void SomniaPagesUseFluentUiLayoutAndThemeResources()
    {
        string pagesDirectory = Path.Combine(
            FindRepositoryRoot(),
            "SomniaWPF",
            "Somnia",
            "Views",
            "Pages");
        string[] pagePaths =
        [
            "OrbitPage.xaml",
            "ModuleCatalogPage.xaml",
            "NotesPage.xaml",
            "TasksPage.xaml",
            "CalendarPage.xaml",
            "FinancePage.xaml",
            "WaterPage.xaml",
            "FocusPage.xaml",
            "HabitsPage.xaml",
            "QuickLinksPage.xaml",
            "PrayerTimesPage.xaml",
            "LocalDataPage.xaml"
        ];

        foreach (string pageName in pagePaths)
        {
            XDocument page = XDocument.Load(Path.Combine(pagesDirectory, pageName));
            string document = page.ToString(SaveOptions.DisableFormatting);

            Assert.Contains(
                "http://schemas.lepo.co/wpfui/2022/xaml",
                document,
                StringComparison.Ordinal);
            Assert.Contains("MaxWidth=\"1000\"", document, StringComparison.Ordinal);
            Assert.DoesNotContain("BorderBrush=\"#", document, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Background=\"#", document, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void NoteEditorUsesThemedFluentWindow()
    {
        string dialogPath = Path.Combine(
            FindRepositoryRoot(),
            "SomniaWPF",
            "Somnia",
            "Views",
            "Dialogs",
            "NoteEditorDialog.xaml");
        XDocument dialog = XDocument.Load(dialogPath);

        Assert.Equal("FluentWindow", dialog.Root?.Name.LocalName);
        Assert.Contains(
            "http://schemas.lepo.co/wpfui/2022/xaml",
            dialog.ToString(SaveOptions.DisableFormatting),
            StringComparison.Ordinal);
        Assert.Contains(
            "TextFillColorPrimaryBrush",
            dialog.ToString(SaveOptions.DisableFormatting),
            StringComparison.Ordinal);
    }

    [Fact]
    public void AllSomniaXamlSymbolIconsAreValid()
    {
        string somniaViewsRoot = Path.Combine(
            FindRepositoryRoot(),
            "SomniaWPF",
            "Somnia",
            "Views");
        HashSet<string> validSymbols = Enum.GetNames<Wpf.Ui.Controls.SymbolRegular>()
            .ToHashSet(StringComparer.Ordinal);
        List<string> invalid = [];

        foreach (string xamlFile in Directory.GetFiles(somniaViewsRoot, "*.xaml", SearchOption.AllDirectories))
        {
            string content = File.ReadAllText(xamlFile);
            foreach (System.Text.RegularExpressions.Match match in
                     System.Text.RegularExpressions.Regex.Matches(content, @"\{ui:SymbolIcon\s+([A-Za-z0-9_]+)"))
            {
                string symbol = match.Groups[1].Value;
                if (!validSymbols.Contains(symbol))
                {
                    invalid.Add($"{Path.GetFileName(xamlFile)}: {symbol}");
                }
            }

            foreach (System.Text.RegularExpressions.Match match in
                     System.Text.RegularExpressions.Regex.Matches(content, @"Symbol=""([A-Za-z0-9_]+)"""))
            {
                string symbol = match.Groups[1].Value;
                if (!validSymbols.Contains(symbol))
                {
                    invalid.Add($"{Path.GetFileName(xamlFile)}: {symbol}");
                }
            }
        }

        Assert.True(invalid.Count == 0, "Invalid SymbolRegular icons found:" + Environment.NewLine + string.Join(Environment.NewLine, invalid));
    }

    [Fact]
    public void TraySomniaCommandHasLocalizedAccessibleNameAndKeepsItsClickHandler()
    {
        string mainWindowPath = Path.Combine(FindRepositoryRoot(), "SomniaWPF", "MainWindow.xaml");
        XElement openSomnia = XDocument.Load(mainWindowPath)
            .Descendants()
            .Single(element => (string?)element.Attribute("{http://schemas.microsoft.com/winfx/2006/xaml}Name") == "NotifyIconOpenSomnia");
        string localizedName = "{DynamicResource TrayIcon_OpenSomniaOption}";

        Assert.Equal(localizedName, (string?)openSomnia.Attribute("Header"));
        Assert.Equal(localizedName, (string?)openSomnia.Attribute("AutomationProperties.Name"));
        Assert.Equal("openSomnia", (string?)openSomnia.Attribute("Click"));
    }

    [Fact]
    public void LegacySettingsWindowIsNeverSpawnedFromTrayOrSettingsRoutes()
    {
        string root = FindRepositoryRoot();
        string mainWindowCs = File.ReadAllText(Path.Combine(root, "SomniaWPF", "MainWindow.xaml.cs"));
        string taskbarWidgetCs = File.ReadAllText(Path.Combine(root, "SomniaWPF", "Controls", "TaskbarWidgetControl.xaml.cs"));
        string settingsWindowCs = File.ReadAllText(Path.Combine(root, "SomniaWPF", "SettingsWindow.xaml.cs"));

        Assert.DoesNotContain("SettingsWindow.ShowInstance", mainWindowCs, StringComparison.Ordinal);
        Assert.DoesNotContain("SettingsWindow.ShowInstance", taskbarWidgetCs, StringComparison.Ordinal);
        Assert.DoesNotContain("new SettingsWindow()", settingsWindowCs, StringComparison.Ordinal);
    }

    private static Dictionary<string, string> ReadSomniaResources(string path) =>
        XDocument.Load(path)
            .Descendants()
            .Select(element => new
            {
                Key = (string?)element.Attribute("{http://schemas.microsoft.com/winfx/2006/xaml}Key"),
                Value = element.Value
            })
            .Where(resource => resource.Key?.StartsWith("Somnia", StringComparison.Ordinal) == true)
            .ToDictionary(resource => resource.Key!, resource => resource.Value, StringComparer.Ordinal);

    private static string FindRepositoryRoot()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (Directory.Exists(Path.Combine(directory.FullName, "SomniaWPF")) &&
                Directory.Exists(Path.Combine(directory.FullName, "Somnia.Tests")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("Could not locate the repository root.");
    }
}
