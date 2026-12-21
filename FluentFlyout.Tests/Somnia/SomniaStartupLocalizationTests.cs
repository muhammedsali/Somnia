using System.IO;
using System.Xml.Linq;
using Xunit;

namespace FluentFlyout.Tests.Somnia;

public sealed class SomniaStartupLocalizationTests
{
    [Fact]
    public void AllDictionariesContainDatabaseFailureMessage()
    {
        string repositoryRoot = FindRepositoryRoot();
        string localizationDirectory = Path.Combine(
            repositoryRoot,
            "FluentFlyoutWPF",
            "Resources",
            "Localization");
        string[] dictionaries = Directory.GetFiles(localizationDirectory, "Dictionary-*.xaml");

        Assert.Equal(29, dictionaries.Length);
        foreach (string dictionary in dictionaries)
        {
            XElement? resource = XDocument.Load(dictionary)
                .Descendants()
                .SingleOrDefault(element => (string?)element.Attribute("{http://schemas.microsoft.com/winfx/2006/xaml}Key") == "SomniaDatabaseInitializationFailed");

            Assert.NotNull(resource);
            Assert.False(string.IsNullOrWhiteSpace(resource!.Value));
        }
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (Directory.Exists(Path.Combine(directory.FullName, "FluentFlyoutWPF")) &&
                Directory.Exists(Path.Combine(directory.FullName, "FluentFlyout.Tests")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate the repository root.");
    }
}
