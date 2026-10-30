namespace Waller.Native.Core.Models;

/// <summary>
/// Picks the image a Folder source shows at a given time. The choice is a pure
/// function of the clock, so rotation needs no saved state and survives restarts:
/// the slot advances every interval and each monitor starts at its own offset.
/// </summary>
public static class WallpaperFolderRotation
{
    public const int DefaultIntervalMinutes = 30;
    public const int MaxIntervalMinutes = 7 * 24 * 60;

    public static int ClampInterval(int intervalMinutes) =>
        intervalMinutes <= 0 ? DefaultIntervalMinutes : Math.Min(intervalMinutes, MaxIntervalMinutes);

    public static long Slot(int intervalMinutes, DateTimeOffset now) =>
        now.ToUnixTimeSeconds() / 60 / ClampInterval(intervalMinutes);

    // ponytail: name order, re-listed on each call; add a shuffle or a cached index if folders get huge.
    public static IReadOnlyList<string> Images(string? folderPath)
    {
        if (string.IsNullOrWhiteSpace(folderPath) || !Directory.Exists(folderPath))
        {
            return [];
        }

        try
        {
            return Directory.EnumerateFiles(folderPath)
                .Where(WallpaperImageFileTypes.IsSupportedImagePath)
                .Order(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    public static string? CurrentImage(WallpaperSource source, int displayIndex, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (source.Kind != WallpaperSourceKind.Folder)
        {
            return null;
        }

        var images = Images(source.FolderPath);
        if (images.Count == 0)
        {
            return null;
        }

        var index = (Slot(source.IntervalMinutes, now) + Math.Max(0, displayIndex)) % images.Count;
        return images[(int)index];
    }
}
