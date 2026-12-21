namespace FluentFlyoutWPF.Classes;

public static class TaskbarMediaSessionSelector
{
    public static T? SelectSpotifySession<T>(
        IEnumerable<T> sessions,
        Func<T, string?> sessionIdSelector)
    {
        ArgumentNullException.ThrowIfNull(sessions);
        ArgumentNullException.ThrowIfNull(sessionIdSelector);

        foreach (var session in sessions)
        {
            if (sessionIdSelector(session)?.Contains("Spotify", StringComparison.OrdinalIgnoreCase) == true)
                return session;
        }

        return default;
    }
}
