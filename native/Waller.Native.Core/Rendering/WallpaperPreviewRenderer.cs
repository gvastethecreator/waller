using Waller.Native.Core.Models;

namespace Waller.Native.Core.Rendering;

public sealed record WallpaperPreviewImage(int Width, int Height, byte[] Bgra);

/// <summary>
/// Renders what Apply would put on one monitor, scaled down, through the same
/// placement code as the real render so the preview matches the desktop.
/// </summary>
public static class WallpaperPreviewRenderer
{
    public static async Task<WallpaperPreviewImage> RenderAsync(
        string imagePath,
        MonitorBounds monitor,
        MonitorBounds? desktop,
        WallpaperPlacement placement,
        int previewWidth,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(monitor);
        ArgumentNullException.ThrowIfNull(placement);

        var scale = Math.Clamp(previewWidth / (double)monitor.Width, 0.01, 1);
        var width = Math.Max(1, (int)Math.Round(monitor.Width * scale));
        var height = Math.Max(1, (int)Math.Round(monitor.Height * scale));
        var source = await ImageSourceDecoder.DecodeAsync(imagePath, cancellationToken, scale);
        var pixels = ImagePlacementRenderer.Render(
            source,
            width,
            height,
            placement,
            SpanArea.For(monitor, desktop, scale));

        var bgra = new byte[checked(width * height * 4)];
        for (int rgb = 0, target = 0; rgb < pixels.Data.Length; rgb += 3, target += 4)
        {
            bgra[target] = pixels.Data[rgb + 2];
            bgra[target + 1] = pixels.Data[rgb + 1];
            bgra[target + 2] = pixels.Data[rgb];
            bgra[target + 3] = 255;
        }

        return new WallpaperPreviewImage(width, height, bgra);
    }
}
