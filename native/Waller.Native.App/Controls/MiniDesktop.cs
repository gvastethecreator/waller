using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Waller.Native.Core.Models;
using Waller.Native.Core.Topology;

namespace Waller.Native.App.Controls;

/// <summary>A small drawing of a whole desktop: every monitor in its place with its wallpaper.</summary>
public sealed partial class MiniDesktop : Canvas
{
    private const double Gap = 1;

    private IReadOnlyList<PresetAssignment> assignments = [];

    public MiniDesktop()
    {
        AutomationProperties.SetAccessibilityView(this, Microsoft.UI.Xaml.Automation.Peers.AccessibilityView.Raw);
        IsHitTestVisible = false;
    }

    public void Show(IReadOnlyList<PresetAssignment> assignments)
    {
        ArgumentNullException.ThrowIfNull(assignments);
        this.assignments = assignments;
        Children.Clear();
        if (assignments.Count == 0)
        {
            return;
        }

        var bounds = assignments.Select(assignment => assignment.SavedMonitor.Bounds).ToList();
        var layout = MonitorTopologyLayout.Calculate(bounds, Width, Height, 1, 1);
        var spanArea = MonitorBounds.Union(this.assignments
            .Where(assignment => assignment.Placement.FitMode == WallpaperFitMode.Span)
            .Select(assignment => assignment.SavedMonitor.Bounds));
        var left = (Width - layout.SurfaceWidth) / 2;
        var top = (Height - layout.SurfaceHeight) / 2;
        for (var index = 0; index < assignments.Count; index++)
        {
            var assignment = assignments[index];
            var tile = layout.TileFor(bounds[index], 1, 1);
            var view = new WallpaperView();
            var screen = new Grid
            {
                Width = Math.Max(1, tile.Width - (2 * Gap)),
                Height = Math.Max(1, tile.Height - (2 * Gap)),
                CornerRadius = (CornerRadius)Application.Current.Resources["WallerMiniMonitorCornerRadius"],
            };
            screen.Children.Add(view);
            SetLeft(screen, left + tile.Left + Gap);
            SetTop(screen, top + tile.Top + Gap);
            Children.Add(screen);
            view.Show(
                assignment,
                bounds[index],
                spanArea,
                WallpaperSourceFiles.CurrentImagePath(assignment, assignment.SavedMonitor, DateTimeOffset.UtcNow));
        }
    }
}
