using SomniaWPF.Somnia.Contracts;

namespace SomniaWPF.Somnia.Services.Interfaces;

// Somnia medya servisi ile Somnia Ana Sayfa arasındaki köprü arayüzü. // Bridge interface between Somnia media manager and Somnia Home page.
public interface IMediaSessionBridge : IDisposable
{
    event Action? SessionChanged;

    MediaSessionSnapshot GetCurrentSnapshot();

    Task TogglePlayPauseAsync();

    Task SkipNextAsync();

    Task SkipPreviousAsync();

    Task OpenPlayerAsync();
}
