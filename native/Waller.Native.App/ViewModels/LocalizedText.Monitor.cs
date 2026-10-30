using Waller.Native.Core.Models;

namespace Waller.Native.App.ViewModels;

public sealed partial record LocalizedText
{
    public string Resolution(int width, int height) => $"{width} x {height}";

    public string ResolutionWithScale(int width, int height, int scalePercent) =>
        scalePercent is 0 or 100
            ? Resolution(width, height)
            : Format(ScaleFormat, Resolution(width, height), scalePercent);

    public string Interval(int minutes) => minutes switch
    {
        _ when minutes % 1440 == 0 => Format(IntervalDaysFormat, minutes / 1440),
        _ when minutes % 60 == 0 => Format(IntervalHoursFormat, minutes / 60),
        _ => Format(IntervalMinutesFormat, minutes),
    };

    public string Bounds(int x, int y) => $"{x}, {y}";

    public string PlacementSummary(WallpaperPlacement placement) =>
        PlacementText.Summary(placement, this);

    public string MonitorStatusSummary(
        MonitorApplyStatus applyStatus,
        string? applyError,
        bool isMissingImageSource,
        bool hasUnsavedPresetChanges)
    {
        var saved = hasUnsavedPresetChanges ? Unsaved : Saved;
        if (isMissingImageSource)
        {
            return $"{MissingSource} - {saved}";
        }

        if (applyStatus == MonitorApplyStatus.Error && !string.IsNullOrWhiteSpace(applyError))
        {
            return $"{Error}: {ApplyErrorLabel(applyError)} - {saved}";
        }

        return $"{ApplyStatus(applyStatus)} - {saved}";
    }
}
