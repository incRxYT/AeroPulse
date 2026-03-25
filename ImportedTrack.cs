using System.Windows.Media;

namespace AeroPulse.Models;

public sealed record ImportedTrack(
    string FilePath,
    string Title,
    string Artist,
    string Album,
    ImageSource? AlbumArt);
