using System.Runtime.InteropServices;
using Waller.Native.Core.Models;

namespace Waller.Native.App.Platform;

/// <summary>Windows display scale (100, 125, 150...) of the monitor at these bounds, or 0 when unknown.</summary>
internal static class MonitorScale
{
    private const uint MonitorDefaultToNull = 0;
    private const int EffectiveDpi = 0;

    public static int Percent(MonitorBounds bounds)
    {
        ArgumentNullException.ThrowIfNull(bounds);

        var center = new Point(bounds.X + (bounds.Width / 2), bounds.Y + (bounds.Height / 2));
        var monitor = MonitorFromPoint(center, MonitorDefaultToNull);
        return monitor == 0 || GetDpiForMonitor(monitor, EffectiveDpi, out var dpiX, out _) != 0
            ? 0
            : (int)Math.Round(dpiX * 100 / 96d);
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct Point(int X, int Y);

    [DllImport("user32.dll")]
    private static extern nint MonitorFromPoint(Point point, uint flags);

    [DllImport("shcore.dll")]
    private static extern int GetDpiForMonitor(nint monitor, int dpiType, out uint dpiX, out uint dpiY);
}
