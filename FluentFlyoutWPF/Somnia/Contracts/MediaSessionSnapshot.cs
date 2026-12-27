using System.Windows.Media;

namespace FluentFlyoutWPF.Somnia.Contracts;

// Ana Sayfa "Şu An Çalıyor" kartı için medya oturumu anlık görüntüsü. // Media session snapshot for the Home "Now Playing" card.
public sealed record MediaSessionSnapshot(
    bool HasActiveSession,
    bool IsPlaying,
    string Title,
    string Artist,
    string SourceAppName,
    ImageSource? Thumbnail);
