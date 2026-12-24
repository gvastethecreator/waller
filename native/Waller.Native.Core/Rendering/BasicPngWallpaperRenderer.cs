using Waller.Native.Core.Models;

namespace Waller.Native.Core.Rendering;

public sealed class BasicPngWallpaperRenderer : IWallpaperRenderer
{
    private readonly RenderedWallpaperStore store;

    public BasicPngWallpaperRenderer(RenderedWallpaperStore store)
    {
        ArgumentNullException.ThrowIfNull(store);
        this.store = store;
    }

    // Decode, resample and PNG encode are CPU bound; keep them off the caller's (UI) thread.
    public Task<RenderedWallpaper> RenderAsync(
        RenderRequest request,
        CancellationToken cancellationToken = default) =>
        Task.Run(() => RenderCoreAsync(request, cancellationToken), cancellationToken);

    private async Task<RenderedWallpaper> RenderCoreAsync(
        RenderRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        var monitor = request.Monitor;
        if (monitor.Bounds.Width <= 0 || monitor.Bounds.Height <= 0)
        {
            throw new InvalidOperationException(
                $"Monitor has invalid render bounds: {monitor.Bounds.Width}x{monitor.Bounds.Height}.");
        }

        var outputPath = store.CreatePath(monitor.Identity.MonitorKey);
        var pixels = request.Assignment.Source.Kind switch
        {
            WallpaperSourceKind.Empty => PixelBuffer.CreateSolid(
                monitor.Bounds.Width,
                monitor.Bounds.Height,
                RgbColor.Black),
            WallpaperSourceKind.SolidColor => PixelBuffer.CreateSolid(
                monitor.Bounds.Width,
                monitor.Bounds.Height,
                RgbColor.FromHex(request.Assignment.Source.ColorHex ?? "#000000")),
            WallpaperSourceKind.Image or WallpaperSourceKind.Folder => ImagePlacementRenderer.Render(
                await ImageSourceDecoder.DecodeAsync(
                    WallpaperSourceFiles.CurrentImagePath(
                        request.Assignment.Source,
                        monitor.Identity.DisplayIndex,
                        DateTimeOffset.UtcNow),
                    cancellationToken),
                monitor.Bounds.Width,
                monitor.Bounds.Height,
                request.Assignment.Placement,
                SpanArea.For(monitor.Bounds, request.Desktop)),
            _ => InvalidSourceKind(request.Assignment.Source.Kind),
        };

        await SolidColorPngWriter.WriteAsync(
            outputPath,
            pixels,
            cancellationToken);

        return new RenderedWallpaper(
            monitor.Identity,
            outputPath,
            monitor.Bounds.Width,
            monitor.Bounds.Height,
            DateTimeOffset.UtcNow);
    }

    private static PixelBuffer InvalidSourceKind(WallpaperSourceKind sourceKind) =>
        throw new ArgumentOutOfRangeException(nameof(sourceKind), sourceKind, "Unknown render source kind.");
}
