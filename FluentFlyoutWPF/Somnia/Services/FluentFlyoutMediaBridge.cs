using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FluentFlyout.Classes.Utils;
using FluentFlyoutWPF.Somnia.Contracts;
using FluentFlyoutWPF.Somnia.Services.Interfaces;
using NLog;
using Windows.Media.Control;
using Windows.Storage.Streams;
using static WindowsMediaController.MediaManager;

namespace FluentFlyoutWPF.Somnia.Services;

// Mevcut FluentFlyout MainWindow medya oturumunu bozmadan Somnia Ana Sayfa'ya bağlayan köprü.
// Adapter bridging the existing FluentFlyout MainWindow media manager to Somnia Home without altering flyout behavior.
public sealed class FluentFlyoutMediaBridge : IMediaSessionBridge
{
    private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
    private readonly MainWindow? mainWindow;
    private bool disposed;

    public FluentFlyoutMediaBridge()
    {
        mainWindow = Application.Current?.MainWindow as MainWindow;
        if (mainWindow is not null)
        {
            mainWindow.mediaManager.OnAnyMediaPropertyChanged += HandleMediaPropertyChanged;
            mainWindow.mediaManager.OnAnyPlaybackStateChanged += HandlePlaybackStateChanged;
            mainWindow.mediaManager.OnAnySessionClosed += HandleSessionClosed;
        }
    }

    public event Action? SessionChanged;

    public MediaSessionSnapshot GetCurrentSnapshot()
    {
        if (mainWindow is null)
        {
            return EmptySnapshot();
        }

        try
        {
            MediaSession? session = mainWindow.GetActiveMediaSession();
            if (session?.ControlSession is null)
            {
                return EmptySnapshot();
            }

            GlobalSystemMediaTransportControlsSessionPlaybackInfo? playbackInfo =
                session.ControlSession.GetPlaybackInfo();
            GlobalSystemMediaTransportControlsSessionPlaybackStatus status =
                playbackInfo?.PlaybackStatus ?? GlobalSystemMediaTransportControlsSessionPlaybackStatus.Closed;

            if (status == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Closed)
            {
                return EmptySnapshot();
            }

            GlobalSystemMediaTransportControlsSessionMediaProperties? props =
                session.ControlSession.TryGetMediaPropertiesAsync().GetAwaiter().GetResult();

            string title = props?.Title?.Trim() ?? string.Empty;
            string artist = props?.Artist?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(title) && string.IsNullOrWhiteSpace(artist))
            {
                return EmptySnapshot();
            }

            (string appName, _) = MediaPlayerData.GetAndCacheMediaPlayerData(session.Id ?? string.Empty);
            ImageSource? thumbnail = TryLoadThumbnail(props?.Thumbnail);

            return new MediaSessionSnapshot(
                HasActiveSession: true,
                IsPlaying: status == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing,
                Title: string.IsNullOrWhiteSpace(title) ? appName : title,
                Artist: string.IsNullOrWhiteSpace(artist) ? appName : artist,
                SourceAppName: string.IsNullOrWhiteSpace(appName) ? "Medya" : appName,
                Thumbnail: thumbnail);
        }
        catch (Exception ex)
        {
            Logger.Debug(ex, "Somnia media bridge could not read current media snapshot.");
            return EmptySnapshot();
        }
    }

    public async Task TogglePlayPauseAsync()
    {
        if (mainWindow is not null)
        {
            await mainWindow.TryTogglePlayPauseAsync();
        }
    }

    public async Task SkipNextAsync()
    {
        if (mainWindow is not null)
        {
            await mainWindow.TrySkipNextAsync();
        }
    }

    public async Task SkipPreviousAsync()
    {
        if (mainWindow is not null)
        {
            await mainWindow.TrySkipPreviousAsync();
        }
    }

    public async Task OpenPlayerAsync()
    {
        if (mainWindow is not null)
        {
            await mainWindow.TryOpenMediaPlayerAsync();
        }
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        if (mainWindow is not null)
        {
            mainWindow.mediaManager.OnAnyMediaPropertyChanged -= HandleMediaPropertyChanged;
            mainWindow.mediaManager.OnAnyPlaybackStateChanged -= HandlePlaybackStateChanged;
            mainWindow.mediaManager.OnAnySessionClosed -= HandleSessionClosed;
        }
    }

    private void HandleMediaPropertyChanged(
        MediaSession mediaSession,
        GlobalSystemMediaTransportControlsSessionMediaProperties mediaProperties) =>
        RaiseSessionChanged();

    private void HandlePlaybackStateChanged(
        MediaSession mediaSession,
        GlobalSystemMediaTransportControlsSessionPlaybackInfo playbackInfo) =>
        RaiseSessionChanged();

    private void HandleSessionClosed(MediaSession mediaSession) =>
        RaiseSessionChanged();

    private void RaiseSessionChanged()
    {
        if (!disposed)
        {
            SessionChanged?.Invoke();
        }
    }

    private static ImageSource? TryLoadThumbnail(IRandomAccessStreamReference? streamReference)
    {
        if (streamReference is null)
        {
            return null;
        }

        try
        {
            using IRandomAccessStreamWithContentType streamWithContent =
                streamReference.OpenReadAsync().GetAwaiter().GetResult();
            using Stream netStream = streamWithContent.AsStreamForRead();
            using MemoryStream copy = new();
            netStream.CopyTo(copy);
            copy.Position = 0;

            BitmapImage image = new();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.DecodePixelWidth = 128;
            image.StreamSource = copy;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch
        {
            return null;
        }
    }

    private static MediaSessionSnapshot EmptySnapshot() =>
        new(false, false, string.Empty, string.Empty, string.Empty, null);
}
