using System.IO;
using System.Xml.Linq;
using Xunit;

namespace FluentFlyout.Tests;

public class MediaFlyoutOutputDevicePickerTests
{
    [Fact]
    public void OutputDevicePicker_is_at_upper_right_outside_media_controls()
    {
        var root = FindWorkspaceRoot();
        XNamespace xaml = "http://schemas.microsoft.com/winfx/2006/xaml";
        var mediaFlyout = XDocument.Load(Path.Combine(root, "FluentFlyoutWPF", "MainWindow.xaml"));
        var rootGrid = mediaFlyout.Root!.Elements().Single(element => element.Name.LocalName == "Grid");

        var picker = mediaFlyout
            .Descendants()
            .SingleOrDefault(element =>
                element.Name.LocalName == "Button" &&
                GetElementName(element, xaml) == "OutputDeviceButton");

        Assert.NotNull(picker);
        Assert.Same(rootGrid, picker.Parent);
        Assert.Equal("Right", (string?)picker.Attribute("HorizontalAlignment"));
        Assert.Equal("Top", (string?)picker.Attribute("VerticalAlignment"));
        Assert.Equal("0,8,44,0", (string?)picker.Attribute("Margin"));
        Assert.DoesNotContain(picker.Ancestors(), element => GetElementName(element, xaml) == "ControlsStackPanel");

        var closeButton = rootGrid.Elements().Single(element => GetElementName(element, xaml) == "MediaFlyoutCloseButton");
        Assert.Equal("0,8,8,0", (string?)closeButton.Attribute("Margin"));

        var songInfo = mediaFlyout.Descendants().Single(element => GetElementName(element, xaml) == "SongInfoStackPanel");
        Assert.Contains(songInfo.Descendants(), element => GetElementName(element, xaml) == "SongTitle");
        Assert.Contains(songInfo.Descendants(), element => GetElementName(element, xaml) == "SongArtist");
    }

    private static string? GetElementName(XElement element, XNamespace xaml) =>
        (string?)element.Attribute(xaml + "Name") ?? (string?)element.Attribute("Name");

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
