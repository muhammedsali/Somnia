using FluentFlyoutWPF.Classes;
using FluentFlyoutWPF.Models;
using Xunit;

namespace FluentFlyout.Tests;

public class AudioOutputDeviceServiceTests
{
    private static readonly AudioOutputDevice Speakers = new("speaker-id", "Speakers", AudioEndpointType.Speakers);
    private static readonly AudioOutputDevice Headphones = new("headphones-id", "Headphones", AudioEndpointType.Headphones);

    [Fact]
    public void GetAvailableDevices_returnsActiveRenderDevices()
    {
        var backend = new FakeAudioOutputDeviceBackend([Speakers, Headphones], "speaker-id");
        var service = new AudioOutputDeviceService(backend);

        Assert.Equal([Speakers, Headphones], service.GetAvailableDevices());
    }

    [Fact]
    public void GetDefaultDeviceId_returnsMultimediaDefault()
    {
        var service = new AudioOutputDeviceService(
            new FakeAudioOutputDeviceBackend([Speakers, Headphones], "headphones-id"));

        Assert.Equal("headphones-id", service.GetDefaultDeviceId());
    }

    [Fact]
    public void SetDefaultDevice_setsAllThreeDefaultRoles()
    {
        var backend = new FakeAudioOutputDeviceBackend([Speakers, Headphones], "speaker-id");
        var service = new AudioOutputDeviceService(backend);

        service.SetDefaultDevice("headphones-id");

        Assert.Equal(
            [
                (AudioOutputRole.Console, "headphones-id"),
                (AudioOutputRole.Multimedia, "headphones-id"),
                (AudioOutputRole.Communications, "headphones-id")
            ],
            backend.SetDefaultCalls);
    }

    [Fact]
    public void SetDefaultDevice_doesNothingForCurrentDefault()
    {
        var backend = new FakeAudioOutputDeviceBackend([Speakers, Headphones], "speaker-id");
        var service = new AudioOutputDeviceService(backend);

        service.SetDefaultDevice("speaker-id");

        Assert.Empty(backend.SetDefaultCalls);
    }

    [Fact]
    public void SetDefaultDevice_rejectsInactiveDevice()
    {
        var backend = new FakeAudioOutputDeviceBackend([Speakers], "speaker-id");
        var service = new AudioOutputDeviceService(backend);

        Assert.Throws<InvalidOperationException>(() => service.SetDefaultDevice("headphones-id"));
        Assert.Empty(backend.SetDefaultCalls);
    }

    [Fact]
    public void SetDefaultDevice_propagatesPolicyFailure()
    {
        var expected = new InvalidOperationException("The selected endpoint is unavailable.");
        var backend = new FakeAudioOutputDeviceBackend([Speakers, Headphones], "speaker-id")
        {
            Failure = expected
        };
        var service = new AudioOutputDeviceService(backend);

        var actual = Assert.Throws<InvalidOperationException>(() => service.SetDefaultDevice("headphones-id"));

        Assert.Same(expected, actual);
        Assert.Single(backend.SetDefaultCalls);
        Assert.Equal(AudioOutputRole.Console, backend.SetDefaultCalls[0].Role);
    }

    private sealed class FakeAudioOutputDeviceBackend(
        IReadOnlyList<AudioOutputDevice> devices,
        string? defaultDeviceId) : IAudioOutputDeviceBackend
    {
        public Exception? Failure { get; init; }
        public List<(AudioOutputRole Role, string DeviceId)> SetDefaultCalls { get; } = [];

        public IReadOnlyList<AudioOutputDevice> GetAvailableDevices() => devices;

        public string? GetDefaultDeviceId() => defaultDeviceId;

        public void SetDefaultDevice(string deviceId, AudioOutputRole role)
        {
            SetDefaultCalls.Add((role, deviceId));

            if (Failure != null)
                throw Failure;
        }
    }
}
