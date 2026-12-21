using System.IO;
using System.Xml.Linq;
using Xunit;

namespace FluentFlyout.Tests;

public class FlyoutRemovalTests
{
    [Fact]
    public void VolumeFlyout_isAbsentFromSettingsAndDashboard()
    {
        var root = FindWorkspaceRoot();
        var settings = XDocument.Load(Path.Combine(root, "FluentFlyoutWPF", "SettingsWindow.xaml"));
        var dashboard = XDocument.Load(Path.Combine(root, "FluentFlyoutWPF", "Pages", "HomePage.xaml"));

        Assert.DoesNotContain(
            settings.Descendants(),
            element => ((string?)element.Attribute("TargetPageType"))?.Contains("VolumeMixerPage", StringComparison.Ordinal) == true);
        Assert.DoesNotContain(
            dashboard.Descendants(),
            element => (string?)element.Attribute("Click") == "VolumeFlyout_Click");
        Assert.False(File.Exists(Path.Combine(root, "FluentFlyoutWPF", "Pages", "VolumeMixerPage.xaml")));
        Assert.False(File.Exists(Path.Combine(root, "FluentFlyoutWPF", "Windows", "VolumeMixerWindow.xaml")));
    }

    [Fact]
    public void TaskbarVisualizer_isAbsentWhileTaskbarWidgetRemains()
    {
        var root = FindWorkspaceRoot();
        var taskbar = XDocument.Load(Path.Combine(root, "FluentFlyoutWPF", "Windows", "TaskbarWindow.xaml"));

        Assert.DoesNotContain(taskbar.Descendants(), element => element.Name.LocalName == "TaskbarVisualizerControl");
        Assert.Contains(taskbar.Descendants(), element => element.Name.LocalName == "TaskbarWidgetControl");
        Assert.False(File.Exists(Path.Combine(root, "FluentFlyoutWPF", "Pages", "TaskbarVisualizerPage.xaml")));
        Assert.False(File.Exists(Path.Combine(root, "FluentFlyoutWPF", "Controls", "TaskbarVisualizerControl.xaml")));
        Assert.False(File.Exists(Path.Combine(root, "FluentFlyoutWPF", "Classes", "Visualizer.cs")));
    }

    [Fact]
    public void TaskbarVisualizerPage_isAbsentFromNavigationAndDashboard()
    {
        var root = FindWorkspaceRoot();
        var settings = XDocument.Load(Path.Combine(root, "FluentFlyoutWPF", "SettingsWindow.xaml"));
        var dashboard = XDocument.Load(Path.Combine(root, "FluentFlyoutWPF", "Pages", "HomePage.xaml"));

        Assert.DoesNotContain(
            settings.Descendants(),
            element => ((string?)element.Attribute("TargetPageType"))?.Contains("TaskbarVisualizerPage", StringComparison.Ordinal) == true);
        Assert.DoesNotContain(
            dashboard.Descendants(),
            element => (string?)element.Attribute("Click") == "TaskbarVisualizer_Click");
    }

    [Fact]
    public void RemovedFlyoutsHaveNoLocalizationResources()
    {
        var root = FindWorkspaceRoot();
        var dictionaries = Directory.GetFiles(
            Path.Combine(root, "FluentFlyoutWPF", "Resources", "Localization"),
            "Dictionary-*.xaml");

        Assert.NotEmpty(dictionaries);
        var englishKeys = XDocument.Load(
                Path.Combine(root, "FluentFlyoutWPF", "Resources", "Localization", "Dictionary-en-US.xaml"))
            .Descendants()
            .Select(element => (string?)element.Attribute(XName.Get("Key", "http://schemas.microsoft.com/winfx/2006/xaml")))
            .Where(key => key != null)
            .ToArray();
        Assert.Contains("OutputDevicePickerTitle", englishKeys);

        foreach (var dictionaryPath in dictionaries)
        {
            var keys = XDocument.Load(dictionaryPath)
                .Descendants()
                .Select(element => (string?)element.Attribute(XName.Get("Key", "http://schemas.microsoft.com/winfx/2006/xaml")))
                .Where(key => key != null)
                .ToArray();

            Assert.DoesNotContain(keys, key =>
                key!.StartsWith("TaskbarVisualizer", StringComparison.Ordinal)
                || key.StartsWith("VolumeFlyout", StringComparison.Ordinal)
                || key.StartsWith("VolumeMixer", StringComparison.Ordinal)
                || key.StartsWith("EnableVolume", StringComparison.Ordinal)
                || key.StartsWith("NextUp", StringComparison.Ordinal)
                || key.StartsWith("EnableNextUp", StringComparison.Ordinal)
                || key.StartsWith("LockKeys", StringComparison.Ordinal)
                || key.StartsWith("EnableLockKeys", StringComparison.Ordinal)
                || key.StartsWith("LockWindow", StringComparison.Ordinal)
                || key.StartsWith("EnableInsertKey", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void NextUpAndLockKeys_areAbsentFromSettingsAndDashboard()
    {
        var root = FindWorkspaceRoot();
        var settings = XDocument.Load(Path.Combine(root, "FluentFlyoutWPF", "SettingsWindow.xaml"));
        var dashboard = XDocument.Load(Path.Combine(root, "FluentFlyoutWPF", "Pages", "HomePage.xaml"));
        var advanced = XDocument.Load(Path.Combine(root, "FluentFlyoutWPF", "Pages", "AdvancedPage.xaml"));
        var onboarding = XDocument.Load(Path.Combine(root, "FluentFlyoutWPF", "Windows", "OnboardingWindow.xaml"));
        var mainWindowCode = File.ReadAllText(Path.Combine(root, "FluentFlyoutWPF", "MainWindow.xaml.cs"));
        var localizationManager = File.ReadAllText(Path.Combine(root, "FluentFlyoutWPF", "Classes", "LocalizationManager.cs"));

        Assert.DoesNotContain(
            settings.Descendants(),
            element => ((string?)element.Attribute("TargetPageType"))?.Contains("NextUpPage", StringComparison.Ordinal) == true
                || ((string?)element.Attribute("TargetPageType"))?.Contains("LockKeysPage", StringComparison.Ordinal) == true);
        Assert.DoesNotContain(
            dashboard.Descendants(),
            element => (string?)element.Attribute("Click") is "NextUp_Click" or "LockKeys_Click");
        Assert.DoesNotContain("VolumeMixerHighlightPerk", dashboard.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("VolumeMixerHighlightPerk", onboarding.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain(advanced.Descendants(), element =>
            element.Attributes().Any(attribute => attribute.Value.Contains("NextUp", StringComparison.Ordinal)
                || attribute.Value.Contains("LockKeys", StringComparison.Ordinal)));
        Assert.DoesNotContain("LockKeysEnabled", onboarding.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("NextUpWindow", mainWindowCode, StringComparison.Ordinal);
        Assert.DoesNotContain("LockWindow", mainWindowCode, StringComparison.Ordinal);
        Assert.DoesNotContain("LockWindow_", localizationManager, StringComparison.Ordinal);
        Assert.Contains("AudioOutputDeviceShortcut.TryGetTarget", mainWindowCode, StringComparison.Ordinal);

        Assert.False(File.Exists(Path.Combine(root, "FluentFlyoutWPF", "Pages", "NextUpPage.xaml")));
        Assert.False(File.Exists(Path.Combine(root, "FluentFlyoutWPF", "Pages", "LockKeysPage.xaml")));
        Assert.False(File.Exists(Path.Combine(root, "FluentFlyoutWPF", "Windows", "NextUpWindow.xaml")));
        Assert.False(File.Exists(Path.Combine(root, "FluentFlyoutWPF", "Windows", "LockWindow.xaml")));
    }

    private static string FindWorkspaceRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory);
             directory != null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "FluentFlyout.sln")))
                return directory.FullName;
        }

        throw new DirectoryNotFoundException("Could not locate FluentFlyout.sln from the test output directory.");
    }
}
