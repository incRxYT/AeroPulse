using System.Windows.Media;

namespace AeroPulse.Models;

public sealed record TrackSnapshot(
    string Title,
    string Artist,
    string Album,
    string SourceApp,
    string PlaybackLabel,
    string PositionLabel,
    string StatusMessage,
    bool IsPlaying,
    bool CanPlay,
    bool CanPause,
    bool CanSkipNext,
    bool CanSkipPrevious,
    bool HasSession,
    ImageSource? AlbumArt);
