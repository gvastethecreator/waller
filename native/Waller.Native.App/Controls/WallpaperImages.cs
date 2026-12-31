using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml.Media.Imaging;
using Waller.Native.Core.Models;
using Waller.Native.Core.Rendering;

namespace Waller.Native.App.Controls;

/// <summary>A picture ready to draw, with the size of the file it came from.</summary>
internal sealed record WallpaperImage(WriteableBitmap Bitmap, int SourceWidth, int SourceHeight);

/// <summary>Decoded pictures shared by every view, dropping the ones not used lately.</summary>
internal static class WallpaperImages
{
    private const long PixelLimit = 24_000_000;

    private static readonly int[] Sides = [160, 320, 640, 1280, 1920];
    private static readonly LinkedList<(string Key, Task<WallpaperImage> Image, long Pixels)> Recent = [];

    /// <summary>The decode size that is enough for a picture drawn this large.</summary>
    public static int SideFor(double longestSide) => Sides.FirstOrDefault(side => side >= longestSide, Sides[^1]);

    public static Task<WallpaperImage> LoadAsync(string path, int side) =>
        GetAsync($"{path}|{File.GetLastWriteTimeUtc(path).Ticks}|{side}", (long)side * side, () =>
            WallpaperPreviewRenderer.DecodeAsync(path, side));

    /// <summary>One monitor as Apply would paint it, for the modes that repeat the picture.</summary>
    public static Task<WallpaperImage> RenderAsync(string path, MonitorBounds monitor, WallpaperPlacement placement, int width) =>
        GetAsync(
            $"{path}|{File.GetLastWriteTimeUtc(path).Ticks}|{monitor.Width}x{monitor.Height}|{placement}|{width}",
            (long)width * width * monitor.Height / monitor.Width,
            () => WallpaperPreviewRenderer.RenderAsync(path, monitor, desktop: null, placement, width));

    private static Task<WallpaperImage> GetAsync(string key, long pixels, Func<Task<WallpaperPreviewImage>> render)
    {
        for (var node = Recent.First; node is not null; node = node.Next)
        {
            if (node.Value.Key == key && !node.Value.Image.IsFaulted)
            {
                Recent.Remove(node);
                Recent.AddFirst(node);
                return node.Value.Image;
            }
        }

        var image = CreateAsync(render);
        Recent.AddFirst((key, image, pixels));
        var total = 0L;
        for (var node = Recent.First; node is not null;)
        {
            var next = node.Next;
            total += node.Value.Pixels;
            if (node != Recent.First && (total > PixelLimit || node.Value.Image.IsFaulted))
            {
                total -= node.Value.Pixels;
                Recent.Remove(node);
            }

            node = next;
        }

        return image;
    }

    private static async Task<WallpaperImage> CreateAsync(Func<Task<WallpaperPreviewImage>> render)
    {
        var pixels = await Task.Run(render);
        var bitmap = new WriteableBitmap(pixels.Width, pixels.Height);
        pixels.Bgra.CopyTo(0, bitmap.PixelBuffer, 0, pixels.Bgra.Length);
        bitmap.Invalidate();
        return new WallpaperImage(bitmap, pixels.SourceWidth, pixels.SourceHeight);
    }
}
