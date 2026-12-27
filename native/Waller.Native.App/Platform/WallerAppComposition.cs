using Waller.Native.App.ViewModels;
using Waller.Native.Core.Models;
using Waller.Native.Core.Rendering;
using Waller.Native.Core.Sessions;
using Waller.Native.Core.Windows;
using Waller.Native.Workflows.Apply;
using Waller.Native.Workflows.MonitorEditing;
using Waller.Native.Workflows.Presets;
using Waller.Native.Workflows.Settings;
using Waller.Native.Workflows.Shell;
using Waller.Native.Workflows.Slideshow;
using Waller.Native.Workflows.Windowing;

namespace Waller.Native.App.Platform;

internal sealed class WallerAppComposition
{
    private static readonly TimeSpan SlideshowCheckInterval = TimeSpan.FromSeconds(30);

    private WallerAppComposition(
        MainWindow window,
        bool startsInTray,
        Microsoft.UI.Dispatching.DispatcherQueueTimer slideshowTimer)
    {
        Window = window;
        StartsInTray = startsInTray;
        SlideshowTimer = slideshowTimer;
    }

    public MainWindow Window { get; }

    /// <summary>Launched by Start with Windows: stay hidden in the tray.</summary>
    public bool StartsInTray { get; }

    private Microsoft.UI.Dispatching.DispatcherQueueTimer SlideshowTimer { get; }

    public static async Task<WallerAppComposition> CreateAsync(
        CancellationToken cancellationToken = default)
    {
        var startInTray = StartupRegistration.LaunchedAtStartup;
        var localData = WallerLocalDataStores.CreateDefault();
        var userSettings = new UserSettingsWorkflow(localData.Settings);
        var presets = new PresetWorkflow(localData.Presets);
        var windowPlacement = new WindowPlacementWorkflow(userSettings);
        var window = new MainWindow(windowPlacement);
        var windowHandle = WinRT.Interop.WindowNative.GetWindowHandle(window);
        var renderer = new BasicPngWallpaperRenderer(localData.RenderedWallpapers);
        var workspace = new ShellWorkspace(ActiveSession.FromMonitors([]));
        var applyService = new WallpaperApplyService(renderer, new DesktopWallpaperApplier());
        var services = new WallerAppServices(
            new WindowsMonitorDetector(),
            new EmptyMonitorDetector(),
            new ImageFilePicker(windowHandle),
            new ApplyWorkflow(applyService, workspace),
            localData,
            new MonitorEditorWorkflow(),
            presets,
            userSettings,
            new RestorePointWorkflow(localData.RestorePoint),
            new SlideshowWorkflow(),
            workspace);
        var viewModel = new MainPageViewModel(services);
        var page = new MainPage(viewModel);
        window.Attach(page);
        await window.RestorePlacementAsync(cancellationToken);
        if (startInTray)
        {
            // The page never loads while hidden, so start the session here for the slideshow.
            try
            {
                await viewModel.InitializeAsync();
            }
            catch (Exception)
            {
                viewModel.ReportInitializationFailure();
            }
        }

        var slideshowTimer = window.DispatcherQueue.CreateTimer();
        slideshowTimer.Interval = SlideshowCheckInterval;
        slideshowTimer.Tick += async (_, _) =>
        {
            try
            {
                await viewModel.Apply.AdvanceSlideshowAsync(DateTimeOffset.UtcNow);
            }
            catch (Exception)
            {
                viewModel.ReportUnexpectedError();
            }
        };
        slideshowTimer.Start();

        return new WallerAppComposition(window, startInTray, slideshowTimer);
    }
}
