using FluentFlyoutWPF.Somnia.Launch;
using Xunit;

namespace FluentFlyout.Tests.Somnia;

public class SomniaLaunchRequestTests
{
    [Fact]
    public void Parse_NoArguments_UsesExistingDefaultRoute()
    {
        Assert.Equal(
            SomniaLaunchDestination.ExistingDefault,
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
            "FluentFlyout_OpenSettings",
            SomniaLaunchRequest.GetExistingInstanceSignalName(SomniaLaunchDestination.ExistingDefault));
    }

    [Fact]
    public void GetExistingInstanceSignalName_SomniaHome_UsesSomniaSignal()
    {
        Assert.Equal(
            "FluentFlyout_OpenSomnia",
            SomniaLaunchRequest.GetExistingInstanceSignalName(SomniaLaunchDestination.SomniaHome));
    }
}
