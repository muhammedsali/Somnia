using FluentFlyoutWPF.Classes;
using FluentFlyoutWPF.Models;
using Xunit;

namespace FluentFlyout.Tests;

public class AudioOutputDeviceShortcutTests
{
    private static readonly AudioOutputDevice Speakers =
        new("speaker-id", "Hoparlör (Realtek(R) Audio)", AudioEndpointType.Speakers);
    private static readonly AudioOutputDevice Headphones =
        new("headphones-id", "Hoparlör (Razer Barracuda X 2.4)", AudioEndpointType.Speakers);

    [Theory]
    [InlineData(0x31, true, true, false, false, "LaptopSpeakers")]
    [InlineData(0x32, true, true, false, false, "Headphones")]
    public void TryGetTarget_mapsCtrlAltNumberShortcuts(
        int virtualKey,
        bool controlPressed,
        bool altPressed,
        bool shiftPressed,
        bool windowsKeyPressed,
        string expectedTarget)
    {
        var result = AudioOutputDeviceShortcut.TryGetTarget(
            virtualKey,
            controlPressed,
            altPressed,
            shiftPressed,
            windowsKeyPressed,
            out var target);

        Assert.True(result);
        Assert.Equal(expectedTarget, target.ToString());
    }

    [Theory]
    [InlineData(0x33, true, true, false, false)]
    [InlineData(0x31, true, false, false, false)]
    [InlineData(0x32, false, true, false, false)]
    [InlineData(0x31, true, true, true, false)]
    [InlineData(0x32, true, true, false, true)]
    public void TryGetTarget_ignoresUnmappedOrModifiedShortcuts(
        int virtualKey,
        bool controlPressed,
        bool altPressed,
        bool shiftPressed,
        bool windowsKeyPressed)
    {
        var result = AudioOutputDeviceShortcut.TryGetTarget(
            virtualKey,
            controlPressed,
            altPressed,
            shiftPressed,
            windowsKeyPressed,
            out _);

        Assert.False(result);
    }

    [Fact]
    public void ResolveUniqueDevice_returnsTargetByFriendlyNameRegardlessOfEndpointType()
    {
        var device = AudioOutputDeviceShortcut.ResolveUniqueDevice(
            [Speakers, Headphones],
            AudioOutputDeviceShortcutTarget.Headphones);

        Assert.Equal(Headphones, device);
    }

    [Fact]
    public void ResolveUniqueDevice_rejectsMissingEndpointType()
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => AudioOutputDeviceShortcut.ResolveUniqueDevice(
                [Headphones],
                AudioOutputDeviceShortcutTarget.LaptopSpeakers));

        Assert.Contains("Realtek(R) Audio", exception.Message);
    }

    [Fact]
    public void ResolveUniqueDevice_rejectsAmbiguousEndpointType()
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => AudioOutputDeviceShortcut.ResolveUniqueDevice(
                [Headphones, new("second-headset-id", "Razer Barracuda USB", AudioEndpointType.Speakers)],
                AudioOutputDeviceShortcutTarget.Headphones));

        Assert.Contains("Razer Barracuda", exception.Message);
    }
}
