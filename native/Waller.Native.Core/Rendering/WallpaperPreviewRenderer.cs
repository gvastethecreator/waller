using Waller.Native.Core.Models;

namespace Waller.Native.Core.Rendering;

/// <summary>Preview pixels, plus the size of the image file they came from.</summary>
public sealed record WallpaperPreviewImage(int Width, int Height, byte[] Bgra, int SourceWidth, int SourceHeight);

/// <summary>
/// Renders what Apply would put on one monitor, scaled down, through the same
/// placement code as the real render so the preview matches the desktop.
/// </summary>
public static class WallpaperPreviewRenderer
{
    /// <summary>Decodes an image scaled down so its longest side fits, with the same decoder Apply uses.</summary>
    public static async Task<WallpaperPreviewImage> DecodeAsync(
        string imagePath,
        int maxSide,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxSide);

        var (width, height) = await ImageSourceDecoder.ReadSizeAsync(imagePath, cancellationToken);
        var pixels = await ImageSourceDecoder.DecodeAsync(
            imagePath,
            cancellationToken,
            Math.Min(1, maxSide / (double)Math.Max(width, height)));
        return new WallpaperPreviewImage(pixels.Width, pixels.Height, ToBgra(pixels), width, height);
    }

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

        var (sourceWidth, sourceHeight) = await ImageSourceDecoder.ReadSizeAsync(imagePath, cancellationToken);
        return new WallpaperPreviewImage(width, height, ToBgra(pixels), sourceWidth, sourceHeight);
    }

    private static byte[] ToBgra(PixelBuffer pixels)
    {
        var bgra = new byte[checked(pixels.Width * pixels.Height * 4)];
        for (int rgb = 0, target = 0; rgb < pixels.Data.Length; rgb += 3, target += 4)
        {
            bgra[target] = pixels.Data[rgb + 2];
            bgra[target + 1] = pixels.Data[rgb + 1];
            bgra[target + 2] = pixels.Data[rgb];
            bgra[target + 3] = 255;
        }

        return bgra;
    }
}
