using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Waller.Native.Core.Models;
using Waller.Native.Core.Rendering;

namespace Waller.Native.App.ViewModels;

/// <summary>
/// Monitor previews rendered by the same placement code as Apply, so Tile,
/// Center, offsets, and Span look on screen as they will on the desktop.
/// </summary>
internal static class MonitorPreviewImage
{
    private const int PreviewWidth = 480;
    private const int MaxCachedPreviews = 48;

    // ponytail: unbounded until it clears at MaxCachedPreviews; an LRU is only worth it for many monitors.
    private static readonly Dictionary<string, ImageSource> Cache = [];

    public static ImageBrush Brush(
        string imagePath,
        MonitorBounds monitor,
        MonitorBounds? desktop,
        WallpaperPlacement placement)
    {
        var brush = new ImageBrush { Stretch = Stretch.UniformToFill };
        var key = string.Join('|', imagePath, File.GetLastWriteTimeUtc(imagePath).Ticks, monitor, desktop, placement);
        if (Cache.TryGetValue(key, out var cached))
        {
            brush.ImageSource = cached;
        }
        else
        {
            _ = LoadAsync(brush, key, imagePath, monitor, desktop, placement);
        }

        return brush;
    }

    private static async Task LoadAsync(
        ImageBrush brush,
        string key,
        string imagePath,
        MonitorBounds monitor,
        MonitorBounds? desktop,
        WallpaperPlacement placement)
    {
        WallpaperPreviewImage image;
        try
        {
            image = await Task.Run(() => WallpaperPreviewRenderer.RenderAsync(
                imagePath,
                monitor,
                desktop,
                placement,
                PreviewWidth));
        }
        catch (Exception)
        {
            // Preview only: Apply reports unreadable images through its own errors.
            return;
        }

        var bitmap = new WriteableBitmap(image.Width, image.Height);
        using (var pixels = bitmap.PixelBuffer.AsStream())
        {
            pixels.Write(image.Bgra);
        }

        bitmap.Invalidate();
        if (Cache.Count >= MaxCachedPreviews)
        {
            Cache.Clear();
        }

        Cache[key] = bitmap;
        brush.ImageSource = bitmap;
    }
}
