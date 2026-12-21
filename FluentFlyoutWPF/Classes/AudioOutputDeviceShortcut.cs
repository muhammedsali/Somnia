using FluentFlyoutWPF.Models;

namespace FluentFlyoutWPF.Classes;

internal enum AudioOutputDeviceShortcutTarget
{
    LaptopSpeakers,
    Headphones
}

internal static class AudioOutputDeviceShortcut
{
    public static bool TryGetTarget(
        int virtualKey,
        bool controlPressed,
        bool altPressed,
        bool shiftPressed,
        bool windowsKeyPressed,
        out AudioOutputDeviceShortcutTarget target)
    {
        target = default;

        if (!controlPressed || !altPressed || shiftPressed || windowsKeyPressed)
            return false;

        switch (virtualKey)
        {
            case 0x31:
                target = AudioOutputDeviceShortcutTarget.LaptopSpeakers;
                return true;
            case 0x32:
                target = AudioOutputDeviceShortcutTarget.Headphones;
                return true;
            default:
                return false;
        }
    }

    public static AudioOutputDevice ResolveUniqueDevice(
        IReadOnlyList<AudioOutputDevice> devices,
        AudioOutputDeviceShortcutTarget target)
    {
        var nameFragment = target switch
        {
            AudioOutputDeviceShortcutTarget.LaptopSpeakers => "Realtek(R) Audio",
            AudioOutputDeviceShortcutTarget.Headphones => "Razer Barracuda",
            _ => throw new ArgumentOutOfRangeException(nameof(target), target, null)
        };

        AudioOutputDevice? match = null;

        foreach (var device in devices)
        {
            if (!device.Name.Contains(nameFragment, StringComparison.OrdinalIgnoreCase))
                continue;

            if (match != null)
                throw new InvalidOperationException($"More than one active output device matching '{nameFragment}' is available.");

            match = device;
        }

        return match ?? throw new InvalidOperationException($"No active output device matching '{nameFragment}' is available.");
    }
}
