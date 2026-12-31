using Waller.Native.Core.Models;
using Waller.Native.Core.Sessions;

namespace Waller.Native.App.ViewModels;

public sealed partial record LocalizedText
{
    public string FitMode(WallpaperFitMode fit) => fit switch
    {
        WallpaperFitMode.Cover => FitCover,
        WallpaperFitMode.Contain => FitContain,
        WallpaperFitMode.Stretch => FitStretch,
        WallpaperFitMode.Center => FitCenter,
        WallpaperFitMode.Tile => FitTile,
        WallpaperFitMode.Span => FitSpan,
        _ => throw new ArgumentOutOfRangeException(nameof(fit), fit, "Unknown fit mode."),
    };

    public string Interval(int minutes) => minutes switch
    {
        _ when minutes % 1440 == 0 => Format(IntervalDaysFormat, minutes / 1440),
        _ when minutes % 60 == 0 => Format(IntervalHoursFormat, minutes / 60),
        _ => Format(IntervalMinutesFormat, minutes),
    };

    /// <summary>What the monitor shows: a file, a rotating folder, or a color.</summary>
    public string Source(WallpaperSource source)
    {
        ArgumentNullException.ThrowIfNull(source);

        return source.Kind switch
        {
            WallpaperSourceKind.Image => source.ImagePath ?? Image,
            WallpaperSourceKind.Folder => Format(FolderSummaryFormat, source.FolderPath ?? Folder, Interval(source.IntervalMinutes)),
            WallpaperSourceKind.SolidColor => source.ColorHex ?? Color,
            WallpaperSourceKind.Empty => ColorHex.Black,
            _ => throw new ArgumentOutOfRangeException(nameof(source), source.Kind, "Unknown source kind."),
        };
    }

    public string ApplyError(string? applyError) => applyError switch
    {
        ApplyErrorCodes.MissingImageSource => MissingImage,
        ApplyErrorCodes.WallpaperApplyFailed => WallpaperApplyFailed,
        _ => ApplyFailed,
    };
}
