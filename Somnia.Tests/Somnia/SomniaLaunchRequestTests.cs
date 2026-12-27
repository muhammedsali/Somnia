using SomniaWPF.Somnia.Launch;
using Xunit;

namespace Somnia.Tests.Somnia;

public class SomniaLaunchRequestTests
{
    [Fact]
    public void Parse_NoArguments_RequestsSomniaHome()
    {
        Assert.Equal(
            SomniaLaunchDestination.SomniaHome,
            SomniaLaunchRequest.Parse(Array.Empty<string>()));
    }

    [Fact]
    public void Parse_SomniaArgument_RequestsSomniaHome()
    {
        Assert.Equal(
            SomniaLaunchDestination.SomniaHome,
            SomniaLaunchRequest.Parse(new[] { "--somnia" }));
    }

    [Fact]
    public void Parse_UnknownArguments_UsesExistingDefaultRoute()
    {
        Assert.Equal(
            SomniaLaunchDestination.ExistingDefault,
            SomniaLaunchRequest.Parse(new[] { "--unknown", "value" }));
    }

    [Fact]
    public void Parse_SomniaArgument_IsCaseInsensitive()
    {
        Assert.Equal(
            SomniaLaunchDestination.SomniaHome,
            SomniaLaunchRequest.Parse(new[] { "--SOMNIA" }));
    }

    [Fact]
    public void Parse_UnrelatedArguments_DoNotChangeDefaultRoute()
    {
        Assert.Equal(
            SomniaLaunchDestination.ExistingDefault,
            SomniaLaunchRequest.Parse(new[] { "--settings", "other" }));
    }

    [Fact]
    public void GetExistingInstanceSignalName_DefaultRoute_UsesSettingsSignal()
    {
        Assert.Equal(
            "Somnia_OpenSettings",
            SomniaLaunchRequest.GetExistingInstanceSignalName(SomniaLaunchDestination.ExistingDefault));
    }

    [Fact]
    public void GetExistingInstanceSignalName_SomniaHome_UsesSomniaSignal()
    {
        Assert.Equal(
            "Somnia_OpenSomnia",
            SomniaLaunchRequest.GetExistingInstanceSignalName(SomniaLaunchDestination.SomniaHome));
    }

    [Fact]
    public void Parse_BackgroundArgument_UsesSilentTrayRoute()
    {
        string[] args = ["--background"];

        Assert.Equal(SomniaLaunchDestination.ExistingDefault, SomniaLaunchRequest.Parse(args));
        Assert.True(SomniaLaunchRequest.IsBackgroundLaunch(args));
        Assert.False(SomniaLaunchRequest.IsBackgroundLaunch(Array.Empty<string>()));
    }

    [Fact]
    public void BuildStartupCommand_QuotesPathAndAppendsBackgroundFlag()
    {
        string command = SomniaLaunchRequest.BuildStartupCommand(@"C:\Users\Muhammed\AppData\Local\Programs\Somnia\Somnia.exe");

        Assert.Equal(
            "\"C:\\Users\\Muhammed\\AppData\\Local\\Programs\\Somnia\\Somnia.exe\" --background",
            command);
    }
}
