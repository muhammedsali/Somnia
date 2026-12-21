using FluentFlyoutWPF.Models;
using NAudio.CoreAudioApi;
using System.Runtime.InteropServices;

namespace FluentFlyoutWPF.Classes;

public interface IAudioOutputDeviceService
{
    IReadOnlyList<AudioOutputDevice> GetAvailableDevices();
    string? GetDefaultDeviceId();
    void SetDefaultDevice(string deviceId);
}

internal enum AudioOutputRole
{
    Console,
    Multimedia,
    Communications
}

internal interface IAudioOutputDeviceBackend
{
    IReadOnlyList<AudioOutputDevice> GetAvailableDevices();
    string? GetDefaultDeviceId();
    void SetDefaultDevice(string deviceId, AudioOutputRole role);
}

public sealed class AudioOutputDeviceService : IAudioOutputDeviceService
{
    private static readonly AudioOutputRole[] DefaultRoles =
    [
        AudioOutputRole.Console,
        AudioOutputRole.Multimedia,
        AudioOutputRole.Communications
    ];

    private readonly IAudioOutputDeviceBackend _backend;

    public AudioOutputDeviceService()
        : this(new WindowsAudioOutputDeviceBackend())
    {
    }

    internal AudioOutputDeviceService(IAudioOutputDeviceBackend backend)
    {
        _backend = backend;
    }

    public IReadOnlyList<AudioOutputDevice> GetAvailableDevices() => _backend.GetAvailableDevices();

    public string? GetDefaultDeviceId() => _backend.GetDefaultDeviceId();

    public void SetDefaultDevice(string deviceId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceId);

        if (!_backend.GetAvailableDevices().Any(device =>
                string.Equals(device.Id, deviceId, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException($"Playback device '{deviceId}' is not currently available.");
        }

        if (string.Equals(GetDefaultDeviceId(), deviceId, StringComparison.OrdinalIgnoreCase))
            return;

        foreach (var role in DefaultRoles)
            _backend.SetDefaultDevice(deviceId, role);
    }
}

internal sealed class WindowsAudioOutputDeviceBackend : IAudioOutputDeviceBackend
{
    public IReadOnlyList<AudioOutputDevice> GetAvailableDevices()
    {
        using var enumerator = new MMDeviceEnumerator();
        var devices = enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active);
        var result = new List<AudioOutputDevice>(devices.Count);

        for (int i = 0; i < devices.Count; i++)
        {
            using var device = devices[i];
            result.Add(new AudioOutputDevice(
                device.ID,
                device.FriendlyName,
                AudioDeviceMonitor.GetEndpointType(device)));
        }

        return result;
    }

    public string? GetDefaultDeviceId()
    {
        using var enumerator = new MMDeviceEnumerator();
        if (!enumerator.HasDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia))
            return null;

        using var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
        return device.ID;
    }

    public void SetDefaultDevice(string deviceId, AudioOutputRole role)
    {
        var policy = (IPolicyConfig)new PolicyConfigClient();
        try
        {
            var result = policy.SetDefaultEndpoint(deviceId, role switch
            {
                AudioOutputRole.Console => Role.Console,
                AudioOutputRole.Multimedia => Role.Multimedia,
                AudioOutputRole.Communications => Role.Communications,
                _ => throw new ArgumentOutOfRangeException(nameof(role), role, null)
            });
            Marshal.ThrowExceptionForHR(result);
        }
        finally
        {
            Marshal.ReleaseComObject(policy);
        }
    }

    [ComImport]
    [Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")]
    private class PolicyConfigClient;

    [ComImport]
    [Guid("F8679F50-850A-41CF-9C72-430F290290C8")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPolicyConfig
    {
        [PreserveSig] int GetMixFormat([MarshalAs(UnmanagedType.LPWStr)] string deviceId, out IntPtr format);
        [PreserveSig] int GetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string deviceId, int defaultFormat, out IntPtr format);
        [PreserveSig] int ResetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string deviceId);
        [PreserveSig] int SetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string deviceId, IntPtr endpointFormat, IntPtr mixFormat);
        [PreserveSig] int GetProcessingPeriod([MarshalAs(UnmanagedType.LPWStr)] string deviceId, int defaultPeriod, out long period, out long minimumPeriod);
        [PreserveSig] int SetProcessingPeriod([MarshalAs(UnmanagedType.LPWStr)] string deviceId, IntPtr period);
        [PreserveSig] int GetShareMode([MarshalAs(UnmanagedType.LPWStr)] string deviceId, IntPtr mode);
        [PreserveSig] int SetShareMode([MarshalAs(UnmanagedType.LPWStr)] string deviceId, IntPtr mode);
        [PreserveSig] int GetPropertyValue([MarshalAs(UnmanagedType.LPWStr)] string deviceId, int store, IntPtr key, IntPtr value);
        [PreserveSig] int SetPropertyValue([MarshalAs(UnmanagedType.LPWStr)] string deviceId, int store, IntPtr key, IntPtr value);
        [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string deviceId, Role role);
        [PreserveSig] int SetEndpointVisibility([MarshalAs(UnmanagedType.LPWStr)] string deviceId, int visible);
    }
}
