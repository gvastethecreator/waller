using System.Runtime.InteropServices;

namespace Waller.Native.Core.Windows;

public static class DesktopWallpaperFiles
{
    /// <summary>Files Windows currently shows as wallpaper, or null when Windows cannot be asked.</summary>
    public static IReadOnlyCollection<string>? TryReadInUse()
    {
        try
        {
            IReadOnlyList<string> paths = [];
            StaThreadRunner.Run(() => paths = new DesktopWallpaperComReader().ReadWallpaperPaths());
            return paths.ToHashSet(StringComparer.OrdinalIgnoreCase);
        }
        catch (Exception error) when (error is COMException or InvalidOperationException or InvalidCastException or PlatformNotSupportedException)
        {
            return null;
        }
    }
}
