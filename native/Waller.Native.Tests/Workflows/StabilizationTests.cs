using System.Globalization;
using Waller.Native.Core.Models;
using Waller.Native.Core.Presets;
using Waller.Native.Core.Rendering;
using Waller.Native.Core.Sessions;
using Waller.Native.Core.Settings;
using Waller.Native.Core.Windows;
using Waller.Native.Workflows.Apply;
using Waller.Native.Workflows.Settings;
using Waller.Native.Workflows.Shell;
using Waller.Native.Workflows.Windowing;

namespace Waller.Native.Tests.Workflows;

public sealed class StabilizationTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "waller-tests", Guid.NewGuid().ToString("N"));

    public StabilizationTests() => Directory.CreateDirectory(root);

    public void Dispose() => Directory.Delete(root, recursive: true);

    [Fact]
    public async Task Rotation_RendersAppliedFolderAndKeepsUnappliedEdits()
    {
        File.WriteAllText(Path.Combine(root, "a.png"), string.Empty);
        var folder = WallpaperSource.FromFolder(root, 30);
        var session = Session(folder);
        var edit = session.Monitors[0].DesiredAssignment with { Source = WallpaperSource.FromSolidColor("#ffffff") };
        var edited = session with { Monitors = [session.Monitors[0].WithPendingAssignment(edit, true)] };
        var renderer = new RecordingRenderer();
        var workflow = new ApplyWorkflow(
            new WallpaperApplyService(renderer, new SuccessfulApplier()),
            new ShellWorkspace(edited));

        var result = await workflow.RunAsync(ApplyWorkflowRequest.MonitorRotation("DISPLAY-1"));

        Assert.Equal(folder, Assert.Single(renderer.Sources));
        var monitor = result.Result!.Session.Monitors[0];
        Assert.Equal(edit, monitor.DesiredAssignment);
        Assert.Equal(folder, monitor.LastAppliedAssignment!.Source);
    }

    [Theory]
    [InlineData(0, 0, 0, 1920, 1080, true)]
    [InlineData(1, 0, 0, 1920, 1080, false)]
    [InlineData(unchecked((int)0x80004005), 0, 0, 1920, 1080, false)]
    [InlineData(0, 0, 0, 0, 0, false)]
    public void MonitorRect_SkipsDetachedMonitors(int hresult, int left, int top, int right, int bottom, bool attached)
    {
        var rect = new DesktopWallpaperRect { Left = left, Top = top, Right = right, Bottom = bottom };

        Assert.Equal(attached, DesktopWallpaperInterop.MonitorRectResultToBounds(hresult, rect) is not null);
    }

    [Fact]
    public void RenderedStore_NeverDeletesFilesWindowsIsShowing()
    {
        var inUse = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var store = new RenderedWallpaperStore(root, () => inUse);
        var onScreen = store.CreatePath("DISPLAY-1");
        File.WriteAllText(onScreen, string.Empty);
        inUse.Add(onScreen);
        for (var index = 0; index < 3; index++)
        {
            Thread.Sleep(5);
            File.WriteAllText(store.CreatePath("DISPLAY-1"), string.Empty);
        }

        Assert.True(File.Exists(onScreen));
        Assert.False(store.Clear().HasFailures);
        Assert.Equal(onScreen, Assert.Single(Directory.EnumerateFiles(store.RenderedDirectory)));
    }

    [Fact]
    public void RenderedStore_DeletesNothingWhenWindowsCannotBeAsked()
    {
        var store = new RenderedWallpaperStore(root, () => null);
        var path = store.CreatePath("DISPLAY-1");
        File.WriteAllText(path, string.Empty);

        Assert.True(store.Clear().HasFailures);
        Assert.True(File.Exists(path));
    }

    [Fact]
    public async Task RestorePoint_WithRejectedValuesIsIgnored()
    {
        var store = new RestorePointStore(root);
        await store.SaveAsync(Session(WallpaperSource.FromSolidColor("#112233")));
        var path = Path.Combine(root, "restore-point.json");
        var json = File.ReadAllText(path);
        Assert.Contains("#112233", json);
        File.WriteAllText(path, json.Replace("#112233", "nope"));

        Assert.Null(await store.LoadAsync());
    }

    [Fact]
    public async Task CorruptSettings_AreBackedUpAndCanBeSavedAgain()
    {
        var path = Path.Combine(root, "settings.json");
        File.WriteAllText(path, "{not json");
        var store = new UserSettingsStore(root);
        var workflow = new WindowPlacementWorkflow(new UserSettingsWorkflow(store));

        var result = await workflow.SaveAsync(new WindowPlacement(1400, 860, 10, 20));

        Assert.True(result.Succeeded);
        Assert.Equal("{not json", File.ReadAllText(path + ".bak"));
        Assert.Equal(1400, (await store.LoadAsync()).WindowWidth);
    }

    [Fact]
    public async Task WindowPlacement_RecentersWhenSavedPositionIsOffScreen()
    {
        var store = new UserSettingsStore(root);
        await store.SaveAsync(UserSettings.Default.WithWindowPlacement(1280, 720, -32000, -32000));
        var workflow = new WindowPlacementWorkflow(new UserSettingsWorkflow(store));
        (int? X, int? Y) asked = default;

        var placement = await workflow.RestoreAsync((x, y) =>
        {
            asked = (x, y);
            return new WindowWorkArea(0, 0, 1920, 1080);
        });

        Assert.Equal((-32000, -32000), asked);
        Assert.Equal(new WindowPlacement(1280, 720, 320, 180), placement);
    }

    [Fact]
    public void GeneratedNames_UseTheGregorianCalendarOnAnyLocale()
    {
        var culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("th-TH");

            Assert.Equal(
                "Preset 2026-06-08 14.35",
                PresetNames.DefaultName(new DateTimeOffset(2026, 6, 8, 14, 35, 0, TimeSpan.Zero)));
            Assert.Contains(
                $"_{DateTime.UtcNow.Year.ToString(CultureInfo.InvariantCulture)}",
                Path.GetFileName(new RenderedWallpaperStore(root).CreatePath("DISPLAY-1")));
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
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

    private sealed class RecordingRenderer : IWallpaperRenderer
    {
        public List<WallpaperSource> Sources { get; } = [];

        public Task<RenderedWallpaper> RenderAsync(
            RenderRequest request,
            CancellationToken cancellationToken = default)
        {
            Sources.Add(request.Assignment.Source);
            return Task.FromResult(new RenderedWallpaper(
                request.Monitor.Identity,
                @"C:\rendered\DISPLAY-1.png",
                request.Monitor.Bounds.Width,
                request.Monitor.Bounds.Height,
                DateTimeOffset.UtcNow));
        }
    }

    private sealed class SuccessfulApplier : IWallpaperApplier
    {
        public Task<ApplyResult> ApplyAsync(
            RenderedWallpaper wallpaper,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(ApplyResult.Success(wallpaper.Monitor));
    }
}
