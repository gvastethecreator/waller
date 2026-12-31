using Waller.Native.Core.Models;

namespace Waller.Native.Core.Rendering;

/// <summary>
/// Where an image lands on one monitor, in monitor pixels, and how far it can be
/// dragged. It wraps the plan Apply renders with, so a view can move the picture
/// under the pointer and still show what the desktop will show.
/// </summary>
public sealed record WallpaperFraming
{
    private const double MinimumPan = 4;

    private WallpaperFraming(ImagePlacementPlan plan)
    {
        IsTile = plan.IsTile;
        X = plan.OriginX;
        Y = plan.OriginY;
        Width = plan.DrawWidth;
        Height = plan.DrawHeight;
        MinX = MaxX = X;
        MinY = MaxY = Y;
    }

    public bool IsTile { get; }

    public double X { get; }

    public double Y { get; }

    public double Width { get; }

    public double Height { get; }

    public double MinX { get; private init; }

    public double MaxX { get; private init; }

    public double MinY { get; private init; }

    public double MaxY { get; private init; }

    public bool CanPan => MaxX - MinX >= MinimumPan || MaxY - MinY >= MinimumPan;

    public static WallpaperFraming Create(
        int sourceWidth,
        int sourceHeight,
        MonitorBounds monitor,
        MonitorBounds? desktop,
        WallpaperPlacement placement)
    {
        ArgumentNullException.ThrowIfNull(monitor);
        ArgumentNullException.ThrowIfNull(placement);

        var span = SpanArea.For(monitor, desktop);
        var plan = ImagePlacementPlan.Create(sourceWidth, sourceHeight, monitor.Width, monitor.Height, placement, span);
        var framing = new WallpaperFraming(plan);
        if (plan.IsTile)
        {
            return framing;
        }

        var spans = placement.FitMode == WallpaperFitMode.Span && span is not null;
        var (left, width) = spans ? (-span!.OffsetX, span.Width) : (0, monitor.Width);
        var (top, height) = spans ? (-span!.OffsetY, span.Height) : (0, monitor.Height);
        return framing with
        {
            MinX = left + Math.Min(0, width - plan.DrawWidth),
            MaxX = left + Math.Max(0, width - plan.DrawWidth),
            MinY = top + Math.Min(0, height - plan.DrawHeight),
            MaxY = top + Math.Max(0, height - plan.DrawHeight),
        };
    }

    /// <summary>The placement that puts the image's top-left corner at this point, kept inside the pan range.</summary>
    public WallpaperPlacement MoveTo(WallpaperPlacement placement, double x, double y)
    {
        ArgumentNullException.ThrowIfNull(placement);

        return CanPan
            ? placement with
            {
                Anchor = WallpaperAnchor.Center,
                OffsetXPercent = OffsetPercent(x, MinX, MaxX),
                OffsetYPercent = OffsetPercent(y, MinY, MaxY),
            }
            : placement;
    }

    private static int OffsetPercent(double origin, double min, double max)
    {
        var half = (max - min) / 2;
        return half < MinimumPan / 2
            ? 0
            : WallpaperPlacement.ClampOffset(
                (int)Math.Round((origin - min - half) * 100 / half, MidpointRounding.AwayFromZero));
    }
}
