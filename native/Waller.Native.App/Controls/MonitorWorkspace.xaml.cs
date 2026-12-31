using System.Collections.Specialized;
using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Waller.Native.App.ViewModels;
using Waller.Native.Core.Topology;
using Windows.System;

namespace Waller.Native.App.Controls;

/// <summary>The desktop as Windows arranges it, with the options of the selected monitor right below it.</summary>
public sealed partial class MonitorWorkspace : UserControl
{
    private const double Gap = 2;
    private const double TopRoom = 14;
    private const double DockRoom = 72;
    private const double DockGap = 12;
    private const double EdgeGap = 20;
    private const double WidestSide = 56;
    private const double CompactWidth = 760;

    private readonly Dictionary<MonitorTileViewModel, Slot> slots = [];
    private readonly MotionValue dockX;
    private readonly MotionValue dockY;
    private bool isDockPlaced;

    public MonitorWorkspace()
    {
        InitializeComponent();
        dockX = new MotionValue(0, value => Canvas.SetLeft(Dock, value), seconds: 0.46, damping: 0.8, precision: 0.2);
        dockY = new MotionValue(0, value => Canvas.SetTop(Dock, value), seconds: 0.46, damping: 0.8, precision: 0.2);
        SizeChanged += (_, _) => Arrange(animates: false);
    }

    public MainPageViewModel? ViewModel
    {
        get;
        set
        {
            if (field is not null)
            {
                field.Monitors.CollectionChanged -= OnMonitorsChanged;
                field.Editor.PropertyChanged -= OnEditorPropertyChanged;
            }

            field = value;
            Dock.ViewModel = value?.Editor;
            Dock.Apply = value?.Apply;
            Bindings.Update();
            if (value is not null)
            {
                value.Monitors.CollectionChanged += OnMonitorsChanged;
                value.Editor.PropertyChanged += OnEditorPropertyChanged;
            }

            ShowMonitors();
        }
    }

    private double MissingRoom => MissingStrip.Visibility == Visibility.Visible ? MissingStrip.ActualHeight : 0;

    private void OnMonitorsChanged(object? sender, NotifyCollectionChangedEventArgs args) => ShowMonitors();

    private void OnEditorPropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName is null or "" or nameof(MonitorEditorViewModel.SelectedMonitor))
        {
            PlaceDock(animates: true);
        }
    }

    private void ShowMonitors()
    {
        var monitors = ViewModel?.Monitors ?? [];
        foreach (var gone in slots.Keys.Except(monitors).ToList())
        {
            slots[gone].Leave(Stage);
            slots.Remove(gone);
        }

        for (var index = 0; index < monitors.Count; index++)
        {
            var monitor = monitors[index];
            if (!slots.TryGetValue(monitor, out var slot))
            {
                var tile = new MonitorTile(monitor, ViewModel!);
                tile.BoundsChanged += () => Arrange(animates: true);
                tile.OptionsRequested += Dock.FocusFirst;
                slot = new Slot(tile);
                slots.Add(monitor, slot);
                Stage.Children.Add(tile);
            }

            slot.Tile.TabIndex = index;
            AutomationProperties.SetPositionInSet(slot.Tile, index + 1);
            AutomationProperties.SetSizeOfSet(slot.Tile, monitors.Count);
        }

        Dock.TabIndex = monitors.Count;
        Arrange(animates: true);
    }

    private void Arrange(bool animates)
    {
        if (ActualWidth <= 0 || ActualHeight <= 0 || slots.Count == 0)
        {
            PlaceDock(animates);
            return;
        }

        Dock.ShowsLabels = ActualWidth >= CompactWidth;
        var side = Math.Min(WidestSide, ActualWidth * 0.05);
        var width = Math.Max(1, ActualWidth - (2 * side));
        var height = Math.Max(1, ActualHeight - TopRoom - DockRoom - MissingRoom);
        var layout = MonitorTopologyLayout.Calculate(slots.Keys.Select(monitor => monitor.Bounds).ToList(), width, height, 1, 1);
        var left = (ActualWidth - layout.SurfaceWidth) / 2;
        var top = TopRoom + ((height - layout.SurfaceHeight) / 2);
        foreach (var (monitor, slot) in slots)
        {
            var tile = layout.TileFor(monitor.Bounds, 1, 1);
            slot.MoveTo(
                left + tile.Left + Gap,
                top + tile.Top + Gap,
                Math.Max(1, tile.Width - (2 * Gap)),
                Math.Max(1, tile.Height - (2 * Gap)),
                animates);
        }

        PlaceDock(animates);
    }

    /// <summary>Keeps the options under the selected monitor and inside the window.</summary>
    private void PlaceDock(bool animates)
    {
        if (ViewModel?.Editor.SelectedMonitor is not { } monitor
            || !slots.TryGetValue(monitor, out var slot)
            || slot.Width <= 0)
        {
            Dock.Visibility = Visibility.Collapsed;
            isDockPlaced = false;
            return;
        }

        Dock.Visibility = Visibility.Visible;
        if (Dock.ActualWidth <= 0)
        {
            return;
        }

        var x = Math.Clamp(
            slot.X + ((slot.Width - Dock.ActualWidth) / 2),
            Math.Min(EdgeGap, Math.Max(0, (ActualWidth - Dock.ActualWidth) / 2)),
            Math.Max(EdgeGap, ActualWidth - Dock.ActualWidth - EdgeGap));
        var y = Math.Max(0, Math.Min(
            slot.Y + slot.Height + DockGap,
            ActualHeight - MissingRoom - Dock.ActualHeight - DockGap));
        if (animates && isDockPlaced)
        {
            dockX.To(x);
            dockY.To(y);
        }
        else
        {
            dockX.Jump(x);
            dockY.Jump(y);
        }

        isDockPlaced = true;
    }

    private void OnDockSizeChanged(object sender, SizeChangedEventArgs args) => PlaceDock(animates: true);

    private void OnMissingStripSizeChanged(object sender, SizeChangedEventArgs args) => Arrange(animates: true);

    private void OnDockKeyDown(object sender, KeyRoutedEventArgs args)
    {
        if (args.Key == VirtualKey.Escape
            && ViewModel?.Editor.SelectedMonitor is { } monitor
            && slots.TryGetValue(monitor, out var slot))
        {
            slot.Tile.Focus(FocusState.Keyboard);
            args.Handled = true;
        }
    }

    private void OnForgetMissingMonitor(MissingMonitorRowViewModel row) =>
        ViewModel?.Editor.ForgetMissingMonitorCommand.Execute(row);

    private void OnUseMissingMonitor(MissingMonitorRowViewModel row) =>
        ViewModel?.Editor.UseMissingMonitorCommand.Execute(row);

    /// <summary>A tile and the place it is going to.</summary>
    private sealed class Slot
    {
        private const double Seconds = 0.42;

        private readonly MotionValue left;
        private readonly MotionValue top;
        private readonly MotionValue width;
        private readonly MotionValue height;
        private readonly MotionValue presence;
        private bool isPlaced;

        public Slot(MonitorTile tile)
        {
            Tile = tile;
            left = new MotionValue(0, value => Canvas.SetLeft(tile, value), Seconds, precision: 0.2);
            top = new MotionValue(0, value => Canvas.SetTop(tile, value), Seconds, precision: 0.2);
            width = new MotionValue(1, value => tile.Width = Math.Max(1, value), Seconds, precision: 0.2);
            height = new MotionValue(1, value => tile.Height = Math.Max(1, value), Seconds, precision: 0.2);
            presence = new MotionValue(1, value => tile.Opacity = Math.Clamp(value, 0, 1), seconds: 0.25, precision: 0.005);
        }

        public MonitorTile Tile { get; }

        public double X => left.Target;

        public double Y => top.Target;

        public double Width => isPlaced ? width.Target : 0;

        public double Height => height.Target;

        public void MoveTo(double x, double y, double tileWidth, double tileHeight, bool animates)
        {
            if (animates && isPlaced)
            {
                left.To(x);
                top.To(y);
                width.To(tileWidth);
                height.To(tileHeight);
                return;
            }

            left.Jump(x);
            top.Jump(y);
            width.Jump(tileWidth);
            height.Jump(tileHeight);
            if (!isPlaced)
            {
                isPlaced = true;
                presence.Jump(0);
                presence.To(1);
            }
        }

        public void Leave(Canvas stage)
        {
            Tile.Detach();
            Tile.IsHitTestVisible = false;
            Tile.IsTabStop = false;
            presence.Settled = () => stage.Children.Remove(Tile);
            presence.To(0);
        }
    }
}
