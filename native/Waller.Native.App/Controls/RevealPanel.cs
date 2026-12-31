using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace Waller.Native.App.Controls;

/// <summary>Opens and closes the room its content takes in a row, so the neighbors slide over instead of jumping.</summary>
public sealed partial class RevealPanel : Panel
{
    private readonly RectangleGeometry clip = new();
    private readonly MotionValue room;

    public RevealPanel()
    {
        room = new MotionValue(0, Apply, seconds: 0.3, precision: 0.002);
        room.Settled = HideWhenClosed;
        Visibility = Visibility.Collapsed;
        Clip = clip;
    }

    public bool IsOpen
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            if (value)
            {
                Visibility = Visibility.Visible;
            }

            if (IsLoaded || !value)
            {
                room.To(value ? 1 : 0);
            }
            else
            {
                room.Jump(1);
            }
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var size = new Size(0, 0);
        foreach (var child in Children)
        {
            child.Measure(new Size(double.PositiveInfinity, availableSize.Height));
            size.Width += child.DesiredSize.Width;
            size.Height = Math.Max(size.Height, child.DesiredSize.Height);
        }

        return new Size(size.Width * Math.Max(0, room.Value), size.Height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var left = 0d;
        foreach (var child in Children)
        {
            child.Arrange(new Rect(left, 0, child.DesiredSize.Width, finalSize.Height));
            left += child.DesiredSize.Width;
        }

        // Leaves room for the focus outline once the content is fully open.
        var edge = room.Value >= 1 ? 4 : 0;
        clip.Rect = new Rect(-edge, -edge, finalSize.Width + (2 * edge), finalSize.Height + (2 * edge));
        return finalSize;
    }

    private void Apply(double value)
    {
        Opacity = Math.Clamp(value, 0, 1);
        InvalidateMeasure();
        InvalidateArrange();
    }

    private void HideWhenClosed()
    {
        if (!IsOpen)
        {
            Visibility = Visibility.Collapsed;
        }
    }
}
