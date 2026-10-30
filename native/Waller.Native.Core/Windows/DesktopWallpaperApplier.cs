using Waller.Native.Core.Models;
using Waller.Native.Core.Rendering;

namespace Waller.Native.Core.Windows;

public sealed class DesktopWallpaperApplier : IWallpaperApplier
{
    private const DesktopWallpaperPosition RenderedWallpaperPosition = DesktopWallpaperPosition.Fill;

    private readonly IDesktopWallpaperWriter writer;
    private readonly IDesktopWallpaperReader? reader;

    public DesktopWallpaperApplier()
        : this(new DesktopWallpaperComWriter(), new DesktopWallpaperComReader())
    {
    }

    internal DesktopWallpaperApplier(IDesktopWallpaperWriter writer, IDesktopWallpaperReader? reader = null)
    {
        ArgumentNullException.ThrowIfNull(writer);
        this.writer = writer;
        this.reader = reader;
    }

    public async Task<ApplyResult> ApplyAsync(RenderedWallpaper wallpaper, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(wallpaper);
        cancellationToken.ThrowIfCancellationRequested();

        if (File.Exists(wallpaper.Path))
        {
            await KeepSolidColorMonitorsAsync(wallpaper, cancellationToken);
        }

        return await ApplyFileAsync(wallpaper, cancellationToken);
    }

    /// <summary>
    /// A solid-color desktop has no wallpaper files. When one monitor gets an image,
    /// Windows fills every other monitor with the theme picture, so those monitors
    /// first get a 1x1 file of the current color (Fill stretches it to a solid screen).
    /// </summary>
    private async Task KeepSolidColorMonitorsAsync(RenderedWallpaper wallpaper, CancellationToken cancellationToken)
    {
        try
        {
            var solidMonitors = reader?.ReadMonitors(cancellationToken)
                .Where(monitor => string.IsNullOrWhiteSpace(monitor.WallpaperPath)
                    && !MonitorKeys.Equals(monitor.MonitorId, wallpaper.Monitor.MonitorKey))
                .ToList();
            if (solidMonitors is not { Count: > 0 } || reader!.BackgroundSource.ColorHex is not { } colorHex)
            {
                return;
            }

            var colorPath = Path.Combine(
                Path.GetDirectoryName(wallpaper.Path)!,
                $"solid-{colorHex.TrimStart('#').ToLowerInvariant()}.png");
            await SolidColorPngWriter.WriteAsync(colorPath, PixelBuffer.CreateSolid(1, 1, RgbColor.FromHex(colorHex)), cancellationToken);
            foreach (var monitor in solidMonitors)
            {
                writer.SetWallpaper(monitor.MonitorId, colorPath, RenderedWallpaperPosition);
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException || DesktopWallpaperApplyErrors.IsRecoverable(error))
        {
            // ponytail: best effort; on failure Windows shows its theme picture on those monitors.
        }
    }

    private Task<ApplyResult> ApplyFileAsync(RenderedWallpaper wallpaper, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(wallpaper);
        cancellationToken.ThrowIfCancellationRequested();

        if (!File.Exists(wallpaper.Path))
        {
            return Task.FromResult(ApplyResult.Failure(
                wallpaper.Monitor,
                ApplyErrorCodes.RenderedWallpaperMissing));
        }

        try
        {
            writer.SetWallpaper(wallpaper.Monitor.MonitorKey, wallpaper.Path, RenderedWallpaperPosition);

            return Task.FromResult(ApplyResult.Success(wallpaper.Monitor));
        }
        catch (Exception error) when (DesktopWallpaperApplyErrors.IsRecoverable(error))
        {
            return Task.FromResult(ApplyResult.Failure(
                wallpaper.Monitor,
                ApplyErrorCodes.WallpaperApplyFailed));
        }
    }
}
