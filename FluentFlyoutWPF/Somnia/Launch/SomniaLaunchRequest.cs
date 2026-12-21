namespace FluentFlyoutWPF.Somnia.Launch;

public enum SomniaLaunchDestination
{
    ExistingDefault,
    SomniaHome
}

public static class SomniaLaunchRequest
{
    public static SomniaLaunchDestination Parse(IReadOnlyList<string> args)
    {
        return args.Count == 0
            || args.Any(argument => string.Equals(argument, "--somnia", StringComparison.OrdinalIgnoreCase))
            ? SomniaLaunchDestination.SomniaHome
            : SomniaLaunchDestination.ExistingDefault;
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
