using Waller.Native.Core.Models;
using Windows.Graphics.Imaging;
using Windows.Storage;
using Windows.Storage.Streams;

namespace Waller.Native.Core.Rendering;

internal static class ImageSourceDecoder
{
    public static async Task<(int Width, int Height)> ReadSizeAsync(
        string? imagePath,
        CancellationToken cancellationToken = default)
    {
        using var stream = await OpenAsync(imagePath, cancellationToken);
        var decoder = await BitmapDecoder.CreateAsync(stream);
        return ((int)decoder.PixelWidth, (int)decoder.PixelHeight);
    }

    public static async Task<PixelBuffer> DecodeAsync(
        string? imagePath,
        CancellationToken cancellationToken = default,
        double scale = 1)
    {
        using var stream = await OpenAsync(imagePath, cancellationToken);
        var decoder = await BitmapDecoder.CreateAsync(stream);
        var width = Math.Max(1, (int)Math.Round(decoder.PixelWidth * Math.Min(scale, 1)));
        var height = Math.Max(1, (int)Math.Round(decoder.PixelHeight * Math.Min(scale, 1)));
        var transform = new BitmapTransform
        {
            ScaledWidth = (uint)width,
            ScaledHeight = (uint)height,
            InterpolationMode = BitmapInterpolationMode.Fant,
        };
        var pixelData = await decoder.GetPixelDataAsync(
            BitmapPixelFormat.Rgba8,
            BitmapAlphaMode.Ignore,
            transform,
            ExifOrientationMode.IgnoreExifOrientation,
            ColorManagementMode.DoNotColorManage);
        cancellationToken.ThrowIfCancellationRequested();

        var rgba = pixelData.DetachPixelData();
        var rgb = new byte[checked(width * height * 3)];

        for (var source = 0; source < rgba.Length; source += 4)
        {
            var target = (source / 4) * 3;
            rgb[target] = rgba[source];
            rgb[target + 1] = rgba[source + 1];
            rgb[target + 2] = rgba[source + 2];
        }

        return new PixelBuffer(width, height, rgb);
    }

    private static async Task<IRandomAccessStreamWithContentType> OpenAsync(
        string? imagePath,
        CancellationToken cancellationToken)
    {
        if (!WallpaperSourcePath.IsExistingImagePath(imagePath))
        {
            throw new WallpaperRenderException(
                ApplyErrorCodes.MissingImageSource,
                "Image source file does not exist.");
        }

        var file = await StorageFile.GetFileFromPathAsync(imagePath);
        cancellationToken.ThrowIfCancellationRequested();
        return await file.OpenReadAsync();
    }
}
