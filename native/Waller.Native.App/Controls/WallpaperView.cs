using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Waller.Native.App.ViewModels;
using Waller.Native.Core.Models;
using Waller.Native.Core.Rendering;
using Windows.Foundation;

namespace Waller.Native.App.Controls;

/// <summary>
/// One monitor's wallpaper as the desktop will show it. A new picture grows in over the old one;
/// a new framing moves the same picture from where it is.
/// </summary>
public sealed partial class WallpaperView : Grid
{
    private readonly RectangleGeometry clip = new();
    private readonly List<Layer> layers = [];
    private MonitorBounds? monitor;
    private MonitorBounds? spanArea;
    private PresetAssignment? assignment;
    private string? imagePath;
    private int request;

    public WallpaperView()
    {
        Clip = clip;
        SizeChanged += OnSizeChanged;
    }

    /// <summary>The picture exists but cannot be opened.</summary>
    public event Action<string>? ImageUnreadable;

    /// <summary>How the picture sits on the monitor; null for a color or while nothing is loaded.</summary>
    public WallpaperFraming? Framing => layers.LastOrDefault()?.Framing;

    /// <summary>Monitor pixels per screen unit.</summary>
    public double PixelsPerUnit => monitor is null || ActualWidth <= 0 ? 1 : monitor.Width / ActualWidth;

    public void Show(
        PresetAssignment assignment,
        MonitorBounds monitor,
        MonitorBounds? spanArea,
        string? imagePath,
        bool followsPointer = false)
    {
        ArgumentNullException.ThrowIfNull(assignment);
        ArgumentNullException.ThrowIfNull(monitor);
        this.assignment = assignment;
        this.monitor = monitor;
        this.spanArea = spanArea;
        this.imagePath = imagePath;
        Refresh(followsPointer);
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs args)
    {
        clip.Rect = new Rect(default, args.NewSize);
        foreach (var layer in layers)
        {
            layer.Resize(args.NewSize, monitor);
        }

        Refresh(followsPointer: true);
    }

    private async void Refresh(bool followsPointer)
    {
        if (assignment is null || monitor is null || ActualWidth <= 0 || ActualHeight <= 0)
        {
            return;
        }

        var version = ++request;
        var placement = assignment.Placement;
        if (imagePath is not { } path)
        {
            ShowColor(ColorHex.BrushFromHex(assignment.Source.ColorHex));
            return;
        }

        var isTile = placement.FitMode == WallpaperFitMode.Tile;
        var content = isTile ? $"{path}|{placement}" : path;
        var top = layers.LastOrDefault();
        var isSame = top?.Content == content;
        if (isSame)
        {
            top!.Place(Frame(top.SourceWidth, top.SourceHeight, placement), animates: !followsPointer);
        }

        try
        {
            var image = isTile
                ? await WallpaperImages.RenderAsync(path, monitor, placement, WallpaperImages.SideFor(PhysicalWidth))
                : await WallpaperImages.LoadAsync(path, WallpaperImages.SideFor(LongestDrawnSide(top, isSame)));
            if (version != request)
            {
                return;
            }

            if (isSame)
            {
                top!.Replace(image);
            }
            else
            {
                AddLayer(new Layer(
                    content,
                    image,
                    isTile ? null : Frame(image.SourceWidth, image.SourceHeight, placement),
                    monitor));
            }
        }
        catch (Exception)
        {
            if (version == request)
            {
                ShowColor(ColorHex.BrushFromHex(ColorHex.Black));
                ImageUnreadable?.Invoke(path);
            }
        }
    }

    private double PhysicalWidth => ActualWidth * (XamlRoot?.RasterizationScale ?? 1);

    private double LongestDrawnSide(Layer? top, bool isSame)
    {
        var view = Math.Max(ActualWidth, ActualHeight) * (XamlRoot?.RasterizationScale ?? 1);
        return isSame && top!.Framing is { } framing
            ? Math.Max(framing.Width, framing.Height) / PixelsPerUnit * (XamlRoot?.RasterizationScale ?? 1)
            : view * 1.5;
    }

    private WallpaperFraming Frame(int width, int height, WallpaperPlacement placement) =>
        WallpaperFraming.Create(width, height, monitor!, spanArea, placement);

    private void ShowColor(SolidColorBrush color)
    {
        if (layers.LastOrDefault() is { Content: null } top)
        {
            top.Paint(color);
        }
        else
        {
            AddLayer(new Layer(color));
        }
    }

    private void AddLayer(Layer layer)
    {
        var isFirst = layers.Count == 0;
        layers.Add(layer);
        Children.Add(layer.Root);
        layer.Resize(new Size(ActualWidth, ActualHeight), monitor);
        layer.Appear(animates: !isFirst, () => RemoveBelow(layer));
    }

    private void RemoveBelow(Layer layer)
    {
        if (!layers.Contains(layer))
        {
            return;
        }

        while (layers[0] != layer)
        {
            Children.Remove(layers[0].Root);
            layers.RemoveAt(0);
        }
    }

    /// <summary>A picture or a color. Positions are in monitor pixels, so resizing the view needs no animation.</summary>
    private sealed class Layer
    {
        private const double FramingSeconds = 0.32;

        private readonly CompositeTransform zoom = new() { ScaleX = 1, ScaleY = 1 };
        private readonly CompositeTransform place = new();
        private readonly Image? picture;
        private readonly MotionValue x;
        private readonly MotionValue y;
        private readonly MotionValue width;
        private readonly MotionValue height;
        private readonly MotionValue presence;
        private double pixelsPerUnitX = 1;
        private double pixelsPerUnitY = 1;

        public Layer(SolidColorBrush color)
            : this(content: null, framing: null, new Rect(0, 0, 1, 1))
        {
            Root.Background = color;
            if (Motion.IsEnabled)
            {
                Root.BackgroundTransition = new BrushTransition { Duration = TimeSpan.FromMilliseconds(200) };
            }
        }

        public Layer(string content, WallpaperImage image, WallpaperFraming? framing, MonitorBounds monitor)
            : this(
                content,
                framing,
                framing is null
                    ? new Rect(0, 0, monitor.Width, monitor.Height)
                    : new Rect(framing.X, framing.Y, framing.Width, framing.Height))
        {
            SourceWidth = image.SourceWidth;
            SourceHeight = image.SourceHeight;
            Root.Background = ColorHex.BrushFromHex(ColorHex.Black);
            picture = new Image { Stretch = Stretch.Fill, RenderTransform = place };
            var canvas = new Canvas();
            canvas.Children.Add(picture);
            Root.Children.Add(canvas);
            Replace(image);
        }

        private Layer(string? content, WallpaperFraming? framing, Rect rect)
        {
            Content = content;
            Framing = framing;
            Root = new Grid { RenderTransform = zoom, RenderTransformOrigin = new Point(0.5, 0.5) };
            x = new MotionValue(rect.X, _ => Draw(), FramingSeconds, precision: 0.5);
            y = new MotionValue(rect.Y, _ => Draw(), FramingSeconds, precision: 0.5);
            width = new MotionValue(rect.Width, _ => Draw(), FramingSeconds, precision: 0.5);
            height = new MotionValue(rect.Height, _ => Draw(), FramingSeconds, precision: 0.5);
            presence = new MotionValue(0, Reveal, seconds: 0.38, precision: 0.002);
        }

        public Grid Root { get; }

        public string? Content { get; }

        public WallpaperFraming? Framing { get; private set; }

        public int SourceWidth { get; }

        public int SourceHeight { get; }

        public void Replace(WallpaperImage image)
        {
            picture!.Source = image.Bitmap;
            picture.Width = image.Bitmap.PixelWidth;
            picture.Height = image.Bitmap.PixelHeight;
            Draw();
        }

        public void Paint(SolidColorBrush color) => Root.Background = color;

        public void Place(WallpaperFraming framing, bool animates)
        {
            if (Framing is null)
            {
                return;
            }

            Framing = framing;
            Move(x, framing.X, animates);
            Move(y, framing.Y, animates);
            Move(width, framing.Width, animates);
            Move(height, framing.Height, animates);
        }

        /// <summary>Each side has its own scale, so rounding never leaves a gap at an edge.</summary>
        public void Resize(Size size, MonitorBounds? monitor)
        {
            if (monitor is not null && size is { Width: > 0, Height: > 0 })
            {
                pixelsPerUnitX = monitor.Width / size.Width;
                pixelsPerUnitY = monitor.Height / size.Height;
            }

            Draw();
        }

        public void Appear(bool animates, Action settled)
        {
            presence.Settled = settled;
            if (animates)
            {
                presence.Jump(0);
                presence.To(1);
            }
            else
            {
                presence.Jump(1);
            }
        }

        private static void Move(MotionValue value, double target, bool animates)
        {
            if (animates)
            {
                value.To(target);
            }
            else
            {
                value.Jump(target);
            }
        }

        private void Reveal(double value)
        {
            Root.Opacity = Math.Clamp(value, 0, 1);
            zoom.ScaleX = zoom.ScaleY = 1.06 - (0.06 * value);
        }

        private void Draw()
        {
            if (picture is null || picture.Width <= 0)
            {
                return;
            }

            place.TranslateX = x.Value / pixelsPerUnitX;
            place.TranslateY = y.Value / pixelsPerUnitY;
            place.ScaleX = width.Value / pixelsPerUnitX / picture.Width;
            place.ScaleY = height.Value / pixelsPerUnitY / picture.Height;
        }
    }
}
