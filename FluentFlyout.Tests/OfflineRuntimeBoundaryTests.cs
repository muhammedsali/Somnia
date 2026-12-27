using System.IO;
using System.Xml.Linq;
using Xunit;

namespace FluentFlyout.Tests;

public class OfflineRuntimeBoundaryTests
{
    [Fact]
    public void MsixManifest_doesNotRequestInternetClient()
    {
        var root = FindWorkspaceRoot();
        var manifest = XDocument.Load(Path.Combine(root, "FluentFlyoutMSIX", "Package.appxmanifest"));

        Assert.DoesNotContain(
            manifest.Descendants().Where(element => element.Name.LocalName == "Capability"),
            capability => string.Equals(
                (string?)capability.Attribute("Name"),
                "internetClient",
                StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void UpdateAndChangelogNavigation_isAbsentFromHomeAndSettings()
    {
        var root = FindWorkspaceRoot();
        var homePath = Path.Combine(root, "FluentFlyoutWPF", "Pages", "HomePage.xaml");
        var settingsCodePath = Path.Combine(root, "FluentFlyoutWPF", "SettingsWindow.xaml.cs");
        var home = XDocument.Load(homePath);
        var homeCode = File.ReadAllText(Path.Combine(root, "FluentFlyoutWPF", "Pages", "HomePage.xaml.cs"));
        var settingsCode = File.ReadAllText(settingsCodePath);

        Assert.DoesNotContain(
            home.Descendants(),
            element => (string?)element.Attribute("Click") is "ViewUpdates_Click" or "CheckForUpdates_Click");
        Assert.DoesNotContain("UpdateStatusText", homeCode, StringComparison.Ordinal);
        Assert.DoesNotContain("CheckForUpdates", homeCode, StringComparison.Ordinal);
        Assert.DoesNotContain("ChangelogService", settingsCode, StringComparison.Ordinal);
        Assert.DoesNotContain("ChangelogWindow", settingsCode, StringComparison.Ordinal);
    }

    [Fact]
    public void RuntimeNetworkClientsAndExternalWebsiteNavigation_areAbsent()
    {
        var root = FindWorkspaceRoot();
        var appRoot = Path.Combine(root, "FluentFlyoutWPF");
        var sourceFiles = Directory.GetFiles(appRoot, "*.cs", SearchOption.AllDirectories)
            .Where(path =>
                !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
                && !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        Assert.NotEmpty(sourceFiles);
        string syncPrefix = Path.Combine(appRoot, "Somnia", "Sync") + Path.DirectorySeparatorChar;
        foreach (var sourcePath in sourceFiles)
        {
            bool isOptInGoogleSync = sourcePath.StartsWith(syncPrefix, StringComparison.OrdinalIgnoreCase);
            var source = File.ReadAllText(sourcePath);
            foreach (var forbiddenApi in new[]
            {
                "FluentFlyoutApiClient",
                "StoreContext",
                "TelemetryService",
                "ExperimentsService",
                "UpdateCheckerService",
                "ChangelogService"
            })
            {
                Assert.DoesNotContain(forbiddenApi, source, StringComparison.Ordinal);
            }

            if (!isOptInGoogleSync)
            {
                Assert.DoesNotContain("HttpClient", source, StringComparison.Ordinal);
                var activeCode = string.Join(
                    Environment.NewLine,
                    source.Split('\n').Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal)));
                Assert.DoesNotContain("https://", activeCode, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("http://", activeCode, StringComparison.OrdinalIgnoreCase);
            }
        }

        var xamlFiles = Directory.GetFiles(appRoot, "*.xaml", SearchOption.AllDirectories)
            .Where(path =>
                !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
                && !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase));
        foreach (var xamlPath in xamlFiles)
        {
            var document = XDocument.Load(xamlPath);
            foreach (var navigateUri in document.Descendants()
                         .Select(element => (string?)element.Attribute("NavigateUri"))
                         .Where(value => value != null))
            {
                Assert.False(
                    Uri.TryCreate(navigateUri, UriKind.Absolute, out var uri)
                    && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps),
                    $"External URL remains in {Path.GetRelativePath(appRoot, xamlPath)}: {navigateUri}");
            }
        }
    }

    [Fact]
    public void TaskbarWidgetDoesNotRequirePremiumUnlockToRender()
    {
        var root = FindWorkspaceRoot();
        var taskbarWindow = File.ReadAllText(Path.Combine(
            root,
            "FluentFlyoutWPF",
            "Windows",
            "TaskbarWindow.xaml.cs"));
        var userSettings = File.ReadAllText(Path.Combine(
            root,
            "FluentFlyoutWPF",
            "ViewModels",
            "UserSettings.cs"));

        Assert.DoesNotContain(
            "!SettingsManager.Current.IsPremiumUnlocked",
            taskbarWindow,
            StringComparison.Ordinal);
        Assert.DoesNotContain(
            "newValue && !SettingsManager.Current.IsPremiumUnlocked",
            userSettings,
            StringComparison.Ordinal);
    }

    [Fact]
    public void WpfProjectHasNoWebOrServerRuntimeDependencies()
    {
        var root = FindWorkspaceRoot();
        var appRoot = Path.Combine(root, "FluentFlyoutWPF");
        var project = XDocument.Load(Path.Combine(appRoot, "FluentFlyout.csproj"));
        var dependencyNames = project
            .Descendants()
            .Where(element => element.Name.LocalName is "PackageReference" or "ProjectReference")
            .Select(element => (string?)element.Attribute("Include") ?? string.Empty)
            .ToArray();

        foreach (var forbiddenDependency in new[]
        {
            "WebView",
            "HttpClient",
            "System.Net.Http",
            "AspNetCore",
            "Kestrel",
            "Node",
            "Express"
        })
        {
            Assert.DoesNotContain(
                dependencyNames,
                name => name.Contains(forbiddenDependency, StringComparison.OrdinalIgnoreCase));
        }

        var sourceFiles = Directory.GetFiles(appRoot, "*.cs", SearchOption.AllDirectories)
            .Where(path =>
                !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
                && !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase));
        string syncPrefix = Path.Combine(appRoot, "Somnia", "Sync") + Path.DirectorySeparatorChar;
        foreach (var sourcePath in sourceFiles)
        {
            if (sourcePath.StartsWith(syncPrefix, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var source = File.ReadAllText(sourcePath);
            foreach (var forbiddenRuntime in new[] { "WebView", "HttpClient", "Kestrel", "node.exe", "NodeRuntime" })
            {
                Assert.DoesNotContain(forbiddenRuntime, source, StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    [Fact]
    public void WpfProjectBundlesXamlImageResourcesForSingleFilePublish()
    {
        var root = FindWorkspaceRoot();
        var appRoot = Path.Combine(root, "FluentFlyoutWPF");
        var project = XDocument.Load(Path.Combine(appRoot, "FluentFlyout.csproj"));
        var resourceIncludes = project
            .Descendants()
            .Where(element => element.Name.LocalName == "Resource")
            .Select(element => (string?)element.Attribute("Include"))
            .Where(include => include is not null)
            .Select(include => include!)
            .Select(include => include.Replace('\\', '/'))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var referencedResources = Directory.GetFiles(appRoot, "*.xaml", SearchOption.AllDirectories)
            .SelectMany(path => XDocument.Load(path).Descendants())
            .SelectMany(element => element.Attributes())
            .Select(attribute => attribute.Value)
            .Where(value => value.StartsWith("/Resources/", StringComparison.OrdinalIgnoreCase)
                            && (value.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                                || value.EndsWith(".ico", StringComparison.OrdinalIgnoreCase)))
            .Select(value => value.TrimStart('/'))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        Assert.NotEmpty(referencedResources);
        foreach (var resource in referencedResources)
        {
            Assert.Contains(resource, resourceIncludes);
        }
    }

    [Fact]
    public void SingleFilePublishProfileExtractsWpfContent()
    {
        var root = FindWorkspaceRoot();
        var profile = XDocument.Load(Path.Combine(
            root,
            "FluentFlyoutWPF",
            "Properties",
            "PublishProfiles",
            "Somnia-win-x64.pubxml"));

        string? includeAllContent = profile
            .Descendants()
            .SingleOrDefault(element => element.Name.LocalName == "IncludeAllContentForSelfExtract")?
            .Value;

        Assert.Equal("true", includeAllContent, ignoreCase: true);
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
