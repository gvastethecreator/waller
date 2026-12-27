using Waller.Native.Core.Models;

namespace Waller.Native.Core.Windows;

internal sealed class DesktopWallpaperComReader : IDesktopWallpaperReader
{
    private IDesktopWallpaper? instance;

    // Created on first use so a missing COM class fails detection (which falls back), not app startup.
    private IDesktopWallpaper desktopWallpaper => instance ??= DesktopWallpaperInterop.CreateDesktopWallpaper();

    public WallpaperPlacement CurrentPlacement =>
        DesktopWallpaperInterop.GetPositionPlacementOrDefault(desktopWallpaper);

    public WallpaperSource BackgroundSource =>
        DesktopWallpaperInterop.GetBackgroundColorSourceOrEmpty(desktopWallpaper);

    public IReadOnlyList<DesktopWallpaperSnapshot> ReadMonitors(CancellationToken cancellationToken)
    {
        var count = DesktopWallpaperInterop.GetMonitorDevicePathCount(desktopWallpaper);
        var monitors = new List<DesktopWallpaperSnapshot>((int)count);

        for (uint index = 0; index < count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var monitorId = DesktopWallpaperInterop.GetMonitorDevicePathAt(desktopWallpaper, index);
            // IDesktopWallpaper also lists monitors that are no longer attached; they have no rectangle.
            if (DesktopWallpaperInterop.TryGetMonitorBounds(desktopWallpaper, monitorId) is not { } bounds)
            {
                continue;
            }

            monitors.Add(new DesktopWallpaperSnapshot(
                monitorId,
                bounds,
                DesktopWallpaperInterop.GetWallpaper(desktopWallpaper, monitorId)));
        }

        return monitors;
    }

    /// <summary>Wallpaper files Windows references for any monitor, attached or not.</summary>
    public IReadOnlyList<string> ReadWallpaperPaths()
    {
        var count = DesktopWallpaperInterop.GetMonitorDevicePathCount(desktopWallpaper);
        var paths = new List<string>();
        for (uint index = 0; index < count; index++)
        {
            var monitorId = DesktopWallpaperInterop.GetMonitorDevicePathAt(desktopWallpaper, index);
            var path = DesktopWallpaperInterop.GetWallpaper(desktopWallpaper, monitorId);
            if (!string.IsNullOrWhiteSpace(path))
            {
                paths.Add(path);
            }
        }

        return paths;
    }
}
