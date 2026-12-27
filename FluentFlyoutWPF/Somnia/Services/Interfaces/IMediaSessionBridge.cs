using FluentFlyoutWPF.Somnia.Contracts;

namespace FluentFlyoutWPF.Somnia.Services.Interfaces;

// FluentFlyout medya servisi ile Somnia Ana Sayfa arasındaki köprü arayüzü. // Bridge interface between FluentFlyout media manager and Somnia Home page.
public interface IMediaSessionBridge : IDisposable
{
    event Action? SessionChanged;

    MediaSessionSnapshot GetCurrentSnapshot();

    Task TogglePlayPauseAsync();

    Task SkipNextAsync();

    Task SkipPreviousAsync();

    Task OpenPlayerAsync();
}
