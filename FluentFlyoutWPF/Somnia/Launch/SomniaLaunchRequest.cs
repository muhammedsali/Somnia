namespace FluentFlyoutWPF.Somnia.Launch;

public enum SomniaLaunchDestination
{
    ExistingDefault,
    SomniaHome
}

// Komut satırı argümanlarını ve Windows başlangıç komutunu yöneten yardımcı sınıf.
// Helper managing command-line launch arguments and silent Windows startup commands.
public static class SomniaLaunchRequest
{
    public const string BackgroundArgument = "--background";

    public static SomniaLaunchDestination Parse(IReadOnlyList<string> args)
    {
        return args.Count == 0
            || args.Any(argument => string.Equals(argument, "--somnia", StringComparison.OrdinalIgnoreCase))
            ? SomniaLaunchDestination.SomniaHome
            : SomniaLaunchDestination.ExistingDefault;
    }

    // Windows açılışında pencere açmadan sessiz tepsi başlangıcı istenip istenmediğini belirler.
    // Determines whether silent tray-only background startup was requested.
    public static bool IsBackgroundLaunch(IReadOnlyList<string> args) =>
        args.Any(argument => string.Equals(argument, BackgroundArgument, StringComparison.OrdinalIgnoreCase));

    // Windows Run kayıt defteri anahtarı için tırnaklı arka plan başlatma komutunu üretir.
    // Builds the quoted background startup command stored in the Windows Run registry key.
    public static string BuildStartupCommand(string executablePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executablePath);
        return $"\"{executablePath.Trim()}\" {BackgroundArgument}";
    }

    public static string GetExistingInstanceSignalName(SomniaLaunchDestination destination)
    {
        return destination switch
        {
            SomniaLaunchDestination.ExistingDefault => "FluentFlyout_OpenSettings",
            SomniaLaunchDestination.SomniaHome => "FluentFlyout_OpenSomnia",
            _ => throw new ArgumentOutOfRangeException(nameof(destination), destination, null)
        };
    }
}
