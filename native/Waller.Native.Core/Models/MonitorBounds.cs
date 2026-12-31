namespace Waller.Native.Core.Models;

public sealed record MonitorBounds
{
    private int width;
    private int height;

    public MonitorBounds(int X, int Y, int Width, int Height)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(Width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(Height);

        this.X = X;
        this.Y = Y;
        width = Width;
        height = Height;
    }

    public int X { get; init; }

    public int Y { get; init; }

    public int Width
    {
        get => width;
        init
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
            width = value;
        }
    }

    public int Height
    {
        get => height;
        init
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
            height = value;
        }
    }

    public int Right => X + Width;

    public int Bottom => Y + Height;

    /// <summary>The rectangle a Span image covers: every monitor set to Span, side by side.</summary>
    public static MonitorBounds? SpanArea(IEnumerable<MonitorSession> monitors) =>
        SpanArea(monitors, monitor => monitor.DesiredAssignment);

    internal static MonitorBounds? SpanArea(
        IEnumerable<MonitorSession> monitors,
        Func<MonitorSession, PresetAssignment?> assignment) =>
        Union(monitors
            .Where(monitor => assignment(monitor)?.Placement.FitMode == WallpaperFitMode.Span)
            .Select(monitor => monitor.Monitor.Bounds));

    public static MonitorBounds? Union(IEnumerable<MonitorBounds> bounds)
    {
        ArgumentNullException.ThrowIfNull(bounds);
        var list = bounds.ToList();
        if (list.Count == 0)
        {
            return null;
        }

        var left = list.Min(item => item.X);
        var top = list.Min(item => item.Y);
        return new MonitorBounds(left, top, list.Max(item => item.Right) - left, list.Max(item => item.Bottom) - top);
    }
}
