using System.ComponentModel;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Waller.Native.App.ViewModels;
using Waller.Native.Core.Models;
using Waller.Native.Core.Rendering;
using Windows.Foundation;
using Windows.System;

namespace Waller.Native.App.Controls;

/// <summary>
/// One monitor drawn with its wallpaper. Dragging it, or the arrow keys, moves the picture inside the monitor.
/// </summary>
public sealed partial class MonitorTile : UserControl
{
    private const double DragThreshold = 3;
    private const double KeyboardStep = 8;
    private const double CompactWidth = 190;

    private static readonly TimeSpan CheckTime = TimeSpan.FromMilliseconds(700);
    private static readonly InputCursor PanCursor = InputSystemCursor.Create(InputSystemCursorShape.SizeAll);

    private readonly MainPageViewModel shell;
    private readonly MotionValue dot;
    private readonly MotionValue pulse;
    private readonly MotionValue check;
    private readonly MotionValue lift;
    private readonly DispatcherTimer checkTimer = new() { Interval = CheckTime };
    private MonitorBounds bounds;
    private Drag? drag;

    internal MonitorTile(MonitorTileViewModel monitor, MainPageViewModel shell)
    {
        ArgumentNullException.ThrowIfNull(monitor);
        ArgumentNullException.ThrowIfNull(shell);
        Monitor = monitor;
        this.shell = shell;
        bounds = monitor.Bounds;
        InitializeComponent();
        dot = new MotionValue(0, _ => DrawDot(), seconds: 0.25, damping: 0.7, precision: 0.005);
        pulse = new MotionValue(1, _ => DrawDot(), seconds: 0.5, precision: 0.02) { Settled = KeepPulsing };
        check = new MotionValue(0, DrawCheck, seconds: 0.25, damping: 0.8, precision: 0.005) { Settled = HideCheck };
        lift = new MotionValue(1, value => Zoom.ScaleX = Zoom.ScaleY = value, seconds: 0.25, damping: 0.7, precision: 0.001);
        checkTimer.Tick += (_, _) =>
        {
            checkTimer.Stop();
            check.To(0);
        };
        Wallpaper.ImageUnreadable += monitor.ReportUnreadableImage;
        monitor.PropertyChanged += OnMonitorPropertyChanged;
        SizeChanged += (_, args) =>
            ProblemText.Visibility = args.NewSize.Width < CompactWidth ? Visibility.Collapsed : Visibility.Visible;
        ShowWallpaper();
        ShowSelection();
        ShowDot();
    }

    /// <summary>The monitor was moved or changed resolution in Windows.</summary>
    internal event Action? BoundsChanged;

    /// <summary>Enter asks for the options of this monitor.</summary>
    internal event Action? OptionsRequested;

    public MonitorTileViewModel Monitor { get; }

    public string AutomationId => $"Monitor{Monitor.Number}";

    internal string Hint => CanPan ? shell.Text.PanHint : shell.Text.OptionsHint;

    private bool CanPan => shell.CanEditSession && Wallpaper.Framing is { CanPan: true };

    internal void Detach()
    {
        checkTimer.Stop();
        Monitor.PropertyChanged -= OnMonitorPropertyChanged;
        Wallpaper.ImageUnreadable -= Monitor.ReportUnreadableImage;
    }

    internal void SelectMonitor() => shell.Editor.SelectMonitorCommand.Execute(Monitor);

    internal void RequestOptions()
    {
        SelectMonitor();
        OptionsRequested?.Invoke();
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new MonitorTileAutomationPeer(this);

    protected override void OnPointerEntered(PointerRoutedEventArgs e)
    {
        base.OnPointerEntered(e);
        ProtectedCursor = CanPan ? PanCursor : null;
    }

    protected override void OnPointerPressed(PointerRoutedEventArgs e)
    {
        base.OnPointerPressed(e);
        var point = e.GetCurrentPoint(this);
        if (point.PointerDeviceType == PointerDeviceType.Mouse && !point.Properties.IsLeftButtonPressed)
        {
            return;
        }

        SelectMonitor();
        Focus(FocusState.Pointer);
        if (CanPan && CapturePointer(e.Pointer))
        {
            drag = new Drag(point.Position, Wallpaper.Framing!, HasMoved: false);
        }

        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerRoutedEventArgs e)
    {
        base.OnPointerMoved(e);
        if (drag is not { } current)
        {
            return;
        }

        var position = e.GetCurrentPoint(this).Position;
        var (x, y) = (position.X - current.Start.X, position.Y - current.Start.Y);
        if (!current.HasMoved && Math.Abs(x) + Math.Abs(y) < DragThreshold)
        {
            return;
        }

        drag = current with { HasMoved = true };
        Move(current.Framing, x, y, followsPointer: true);
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerRoutedEventArgs e)
    {
        base.OnPointerReleased(e);
        ReleasePointerCapture(e.Pointer);
        e.Handled = true;
    }

    protected override void OnPointerCaptureLost(PointerRoutedEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        drag = null;
    }

    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        base.OnKeyDown(e);
        var (x, y) = e.Key switch
        {
            VirtualKey.Left => (-1, 0),
            VirtualKey.Right => (1, 0),
            VirtualKey.Up => (0, -1),
            VirtualKey.Down => (0, 1),
            _ => (0, 0),
        };
        if (e.Key == VirtualKey.Enter)
        {
            RequestOptions();
        }
        else if (e.Key == VirtualKey.Space)
        {
            SelectMonitor();
        }
        else if ((x, y) != (0, 0) && CanPan)
        {
            Nudge(Wallpaper.Framing!, x, y);
        }
        else
        {
            return;
        }

        e.Handled = true;
    }

    protected override void OnDragOver(DragEventArgs e)
    {
        base.OnDragOver(e);
        if (shell.CanEditSession && WallpaperDrop.Accept(e, shell.Text.UseAsWallpaper))
        {
            lift.To(1.03);
        }
    }

    protected override void OnDragLeave(DragEventArgs e)
    {
        base.OnDragLeave(e);
        lift.To(1);
    }

    protected override async void OnDrop(DragEventArgs e)
    {
        base.OnDrop(e);
        lift.To(1);
        if (await WallpaperDrop.PathAsync(e) is { } path)
        {
            shell.Editor.Drop(Monitor, path);
        }
    }

    /// <summary>One key press moves the picture a little, but always at least one visible step.</summary>
    private void Nudge(WallpaperFraming framing, int x, int y)
    {
        var step = KeyboardStep * Wallpaper.PixelsPerUnit;
        var dx = x * Math.Max(step, (framing.MaxX - framing.MinX) / 200);
        var dy = y * Math.Max(step, (framing.MaxY - framing.MinY) / 200);
        shell.Editor.Place(
            Monitor,
            framing.MoveTo(Monitor.Assignment.Placement, framing.X + dx, framing.Y + dy),
            followsPointer: false);
    }

    private void Move(WallpaperFraming framing, double x, double y, bool followsPointer) => shell.Editor.Place(
        Monitor,
        framing.MoveTo(
            Monitor.Assignment.Placement,
            framing.X + (x * Wallpaper.PixelsPerUnit),
            framing.Y + (y * Wallpaper.PixelsPerUnit)),
        followsPointer);

    private void OnMonitorPropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        switch (args.PropertyName)
        {
            case nameof(MonitorTileViewModel.Assignment):
                ShowWallpaper();
                if (bounds != Monitor.Bounds)
                {
                    bounds = Monitor.Bounds;
                    BoundsChanged?.Invoke();
                }

                break;
            case nameof(MonitorTileViewModel.IsSelected):
                ShowSelection();
                break;
            case nameof(MonitorTileViewModel.IsPending) or nameof(MonitorTileViewModel.HasProblem):
                ShowDot();
                break;
            case nameof(MonitorTileViewModel.Progress):
                ShowProgress();
                break;
        }
    }

    private void ShowWallpaper() => Wallpaper.Show(
        Monitor.Assignment,
        Monitor.Bounds,
        Monitor.SpanArea,
        Monitor.ImagePath,
        Monitor.FollowsPointer);

    private void ShowSelection()
    {
        VisualStateManager.GoToState(this, Monitor.IsSelected ? "Selected" : "NotSelected", useTransitions: true);
        if (Monitor.IsSelected && AutomationPeer.ListenerExists(AutomationEvents.SelectionItemPatternOnElementSelected))
        {
            FrameworkElementAutomationPeer.CreatePeerForElement(this)
                .RaiseAutomationEvent(AutomationEvents.SelectionItemPatternOnElementSelected);
        }
    }

    private void ShowDot()
    {
        VisualStateManager.GoToState(this, Monitor.HasProblem ? "ProblemDot" : "PendingDot", useTransitions: true);
        var target = Monitor.IsPending || Monitor.HasProblem ? 1 : 0;
        if (IsLoaded)
        {
            dot.To(target);
        }
        else
        {
            dot.Jump(target);
        }
    }

    private void ShowProgress()
    {
        switch (Monitor.Progress)
        {
            case MonitorApplyStatus.Applying:
                if (Motion.IsEnabled)
                {
                    pulse.To(1.5);
                }

                break;
            case MonitorApplyStatus.Applied:
                pulse.To(1);
                Check.Visibility = Visibility.Visible;
                check.To(1);
                checkTimer.Stop();
                checkTimer.Start();
                break;
            default:
                pulse.To(1);
                break;
        }
    }

    private void KeepPulsing()
    {
        if (Monitor.Progress == MonitorApplyStatus.Applying && Motion.IsEnabled)
        {
            pulse.To(pulse.Target > 1 ? 1 : 1.5);
        }
    }

    private void DrawDot()
    {
        DotRoom.Width = 14 * Math.Max(0, dot.Value);
        DotZoom.ScaleX = DotZoom.ScaleY = Math.Max(0, dot.Value) * pulse.Value;
    }

    private void DrawCheck(double value)
    {
        Check.Opacity = Math.Clamp(value, 0, 1);
        CheckZoom.ScaleX = CheckZoom.ScaleY = 0.6 + (0.4 * value);
    }

    private void HideCheck()
    {
        if (check.Target == 0)
        {
            Check.Visibility = Visibility.Collapsed;
        }
    }

    private sealed record Drag(Point Start, WallpaperFraming Framing, bool HasMoved);
}

/// <summary>Reads as one item of the monitors list; invoking it goes to its options.</summary>
internal sealed partial class MonitorTileAutomationPeer(MonitorTile owner)
    : FrameworkElementAutomationPeer(owner), ISelectionItemProvider, IInvokeProvider
{
    public bool IsSelected => owner.Monitor.IsSelected;

    public IRawElementProviderSimple? SelectionContainer => null;

    public void AddToSelection() => Select();

    public void RemoveFromSelection()
    {
        // One monitor is always selected.
    }

    public void Select() => owner.SelectMonitor();

    public void Invoke() => owner.RequestOptions();

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ListItem;

    protected override string GetHelpTextCore() => owner.Hint;

    protected override string GetClassNameCore() => nameof(MonitorTile);

    protected override object? GetPatternCore(PatternInterface patternInterface) =>
        patternInterface is PatternInterface.SelectionItem or PatternInterface.Invoke
            ? this
            : base.GetPatternCore(patternInterface);
}
