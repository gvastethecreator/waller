using Waller.Native.Core.Models;
using Waller.Native.Core.Presets;
using Waller.Native.Core.Rendering;
using Waller.Native.Workflows.Apply;
using Waller.Native.Workflows.Slideshow;

namespace Waller.Native.Tests.Workflows;

public sealed class RotationAndRestoreTests : IDisposable
{
    private static readonly DateTimeOffset Noon = new(2026, 10, 30, 12, 0, 0, TimeSpan.Zero);
    private readonly string root = Path.Combine(Path.GetTempPath(), "waller-tests", Guid.NewGuid().ToString("N"));

    public RotationAndRestoreTests() => Directory.CreateDirectory(root);

    public void Dispose() => Directory.Delete(root, recursive: true);

    [Fact]
    public void SpanPlan_ShowsEachMonitorItsSliceOfOneDesktopImage()
    {
        // Two 2x1 monitors side by side form a 4x1 desktop; a 4x1 image covers it exactly.
        var desktop = new MonitorBounds(0, 0, 4, 1);
        var span = new WallpaperPlacement(WallpaperFitMode.Span, WallpaperAnchor.Center);

        var left = ImagePlacementPlan.Create(4, 1, 2, 1, span, SpanArea.For(new MonitorBounds(0, 0, 2, 1), desktop));
        var right = ImagePlacementPlan.Create(4, 1, 2, 1, span, SpanArea.For(new MonitorBounds(2, 0, 2, 1), desktop));

        Assert.Equal((0, 4), (left.OriginX, left.DrawWidth));
        Assert.Equal((-2, 4), (right.OriginX, right.DrawWidth));
    }

    [Fact]
    public void FolderRotation_AdvancesPerSlotAndOffsetsEachMonitor()
    {
        foreach (var name in new[] { "a.png", "b.jpg", "c.png", "notes.txt" })
        {
            File.WriteAllText(Path.Combine(root, name), string.Empty);
        }

        var source = WallpaperSource.FromFolder(root, 60);
        var now = WallpaperFolderRotation.CurrentImage(source, 1, Noon);
        var nextHour = WallpaperFolderRotation.CurrentImage(source, 1, Noon.AddHours(1));
        var otherMonitor = WallpaperFolderRotation.CurrentImage(source, 2, Noon);

        Assert.Equal(3, WallpaperFolderRotation.Images(root).Count);
        Assert.NotEqual(now, nextHour);
        Assert.Equal(nextHour, otherMonitor);
        Assert.True(WallpaperSourceFiles.IsMissingImageFile(WallpaperSource.FromFolder(Path.Combine(root, "missing"), 60)));
    }

    [Fact]
    public void Slideshow_RotatesOnlyAppliedFolderMonitorsWhenTheSlotChanges()
    {
        var applied = Session(WallpaperSource.FromFolder(root, 30));
        var notApplied = applied with { Monitors = [applied.Monitors[0] with { LastAppliedAssignment = null }] };
        var slideshow = new SlideshowWorkflow();

        Assert.Empty(new SlideshowWorkflow().DueMonitorKeys(notApplied, Noon.AddHours(5)));
        Assert.Empty(slideshow.DueMonitorKeys(applied, Noon));
        Assert.Empty(slideshow.DueMonitorKeys(applied, Noon.AddMinutes(10)));
        Assert.Equal(new[] { "DISPLAY-1" }, slideshow.DueMonitorKeys(applied, Noon.AddMinutes(30)));

        var edited = Session(WallpaperSource.FromFolder(root, 5));
        edited = edited with
        {
            Monitors = [edited.Monitors[0] with { LastAppliedAssignment = applied.Monitors[0].LastAppliedAssignment }],
        };
        Assert.Empty(slideshow.DueMonitorKeys(edited, Noon.AddHours(1)));
        slideshow.Resume(applied);
        Assert.Empty(slideshow.DueMonitorKeys(edited, Noon.AddHours(2)));

        var resumed = new SlideshowWorkflow();
        resumed.Resume(notApplied);
        Assert.Equal(new[] { "DISPLAY-1" }, resumed.DueMonitorKeys(notApplied, Noon));
        Assert.Empty(resumed.DueMonitorKeys(notApplied, Noon.AddMinutes(1)));
    }

    [Fact]
    public async Task RestorePoint_QueuesTheWallpapersThatWereOnScreen()
    {
        var onScreen = WallpaperSource.FromSolidColor("#112233");
        var session = Session(onScreen);
        var edited = session with
        {
            Monitors =
            [
                session.Monitors[0].WithPendingAssignment(
                    session.Monitors[0].DesiredAssignment with { Source = WallpaperSource.FromSolidColor("#ffffff") },
                    true),
            ],
        };
        var workflow = new RestorePointWorkflow(new RestorePointStore(root));

        Assert.Null(await workflow.RestoreSessionAsync(edited));
        Assert.True(await workflow.CaptureAsync(edited));
        var restored = await workflow.RestoreSessionAsync(edited);

        Assert.Equal(onScreen, restored!.Monitors[0].DesiredAssignment.Source);
        Assert.Null(restored.BasedOnPreset);
    }

    [Fact]
    public void RenderedStore_KeepsOnlyTheNewestEarlierRenderPerMonitor()
    {
        var store = new RenderedWallpaperStore(root);
        var paths = new List<string>();
        for (var index = 0; index < 4; index++)
        {
            var path = store.CreatePath("DISPLAY-1");
            File.WriteAllText(path, string.Empty);
            paths.Add(path);
            Thread.Sleep(5);
        }

        File.WriteAllText(store.CreatePath("DISPLAY-2"), string.Empty);

        Assert.Equal(paths[^2..], Directory.EnumerateFiles(store.RenderedDirectory)
            .Where(paths.Contains)
            .Order(StringComparer.Ordinal));
        Assert.Equal(3, Directory.EnumerateFiles(store.RenderedDirectory).Count());
    }

    private static ActiveSession Session(WallpaperSource source) =>
        ActiveSession.FromMonitors(
        [
            new MonitorSnapshot(
                new MonitorIdentity("DISPLAY-1", "DISPLAY-1", 1, 1920, 1080, 0, 0),
                "Display 1",
                source,
                WallpaperPlacement.Default),
        ]);
}
