using FluentFlyoutWPF.Classes;
using Xunit;

namespace FluentFlyout.Tests;

public class TaskbarMediaSessionSelectorTests
{
    [Fact]
    public void SelectSpotifySession_returnsSpotifyAfterOtherPlayers()
    {
        string[] sessions =
        [
            "chrome.exe",
            "Spotify.exe",
            "SpotifyAB.SpotifyMusic_123!Spotify"
        ];

        var selected = TaskbarMediaSessionSelector.SelectSpotifySession(sessions, id => id);

        Assert.Equal("Spotify.exe", selected);
    }

    [Fact]
    public void SelectSpotifySession_returnsNullWhenSpotifyIsAbsent()
    {
        string[] sessions = ["chrome.exe", "msedge.exe"];

        var selected = TaskbarMediaSessionSelector.SelectSpotifySession(sessions, id => id);

        Assert.Null(selected);
    }

    [Fact]
    public void SelectSpotifySession_ignoresBrowserSessions()
    {
        var sessions = new[]
        {
            new MediaSessionIdentity("chrome.exe", "Spotify Web Player"),
            new MediaSessionIdentity("msedge.exe", "Spotify")
        };

        var selected = TaskbarMediaSessionSelector.SelectSpotifySession(sessions, session => session.Id);

        Assert.Null(selected);
    }

    [Fact]
    public void SelectSpotifySession_matchesPackagedSpotifyId()
    {
        string[] sessions = ["chrome.exe", "SpotifyAB.SpotifyMusic_123!Spotify"];

        var selected = TaskbarMediaSessionSelector.SelectSpotifySession(sessions, id => id);

        Assert.Equal("SpotifyAB.SpotifyMusic_123!Spotify", selected);
    }

    private sealed record MediaSessionIdentity(string Id, string Title);
}
