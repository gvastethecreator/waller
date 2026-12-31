using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace Waller.Native.App.Controls;

/// <summary>Opens a flyout growing from its button and closes it back into it.</summary>
internal sealed class FlyoutMotion
{
    private readonly Flyout flyout;
    private readonly CompositeTransform zoom = new();
    private readonly MotionValue presence;
    private FlyoutPresenter? presenter;
    private bool isClosing;

    private FlyoutMotion(Flyout flyout)
    {
        this.flyout = flyout;
        presence = new MotionValue(0, Apply, seconds: 0.22, precision: 0.004) { Settled = CloseWhenGone };
        flyout.AreOpenCloseAnimationsEnabled = false;
        flyout.Opened += OnOpened;
        flyout.Closing += OnClosing;
    }

    public static void Attach(Flyout flyout)
    {
        ArgumentNullException.ThrowIfNull(flyout);
        _ = new FlyoutMotion(flyout);
    }

    private void OnOpened(object? sender, object args)
    {
        isClosing = false;
        presenter ??= FindPresenter(flyout.Content);
        if (presenter is null)
        {
            return;
        }

        presenter.RenderTransform = zoom;
        presenter.RenderTransformOrigin = Origin(presenter, flyout.Target);
        presence.Jump(0);
        presence.To(1);
    }

    private void OnClosing(FlyoutBase sender, FlyoutBaseClosingEventArgs args)
    {
        if (isClosing || presenter is null || !Motion.IsEnabled)
        {
            return;
        }

        isClosing = true;
        args.Cancel = true;
        presence.To(0);
    }

    private void CloseWhenGone()
    {
        if (isClosing && presence.Target == 0)
        {
            flyout.Hide();
        }
    }

    private void Apply(double value)
    {
        if (presenter is not null)
        {
            presenter.Opacity = Math.Clamp(value, 0, 1);
            zoom.ScaleX = zoom.ScaleY = 0.86 + (0.14 * value);
        }
    }

    private static Point Origin(FlyoutPresenter presenter, FrameworkElement? target)
    {
        if (target is null || presenter.ActualWidth <= 0)
        {
            return new Point(0.5, 0);
        }

        var from = target.TransformToVisual(null).TransformPoint(new Point(target.ActualWidth / 2, 0));
        var to = presenter.TransformToVisual(null).TransformPoint(default);
        return new Point(
            Math.Clamp((from.X - to.X) / presenter.ActualWidth, 0, 1),
            to.Y < from.Y ? 1 : 0);
    }

    private static FlyoutPresenter? FindPresenter(DependencyObject? content)
    {
        while (content is not null and not FlyoutPresenter)
        {
            content = VisualTreeHelper.GetParent(content);
        }

        return content as FlyoutPresenter;
    }
}
