// From the repository root, run .agents/skills/winui-ui-testing/scripts/Capture-WinUI.ps1
// -Project native/Waller.Native.App/Waller.Native.App.csproj -Fixture scripts/ui-capture/Waller.cs
// -Scenario workspace -Width 1240 -Height 790 -Theme dark -Output .scratch/ui-capture/workspace.png
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Waller.Native.App.Controls;
using Waller.Native.App;
using Waller.Native.App.Platform;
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

namespace WinUIProof
{
    internal sealed partial class CaptureApp : App
    {
        private MainPage CreateView()
        {
            if (Scenario is not ("default" or "workspace" or "settings" or "save-as" or "presets" or "presets-empty" or "delete" or "no-monitors"))
                throw new ArgumentException($"Unknown scenario: {Scenario}");

            var data = WallerLocalDataStores.Create(DataDirectory);
            var devices = new SampleDesktop(hasMonitors: Scenario != "no-monitors");
            var workspace = new ShellWorkspace(ActiveSession.FromMonitors([]));
            var renderer = new BasicPngWallpaperRenderer(data.RenderedWallpapers);
            var model = new MainPageViewModel(
                devices, devices, devices,
                new ApplyWorkflow(new WallpaperApplyService(renderer, devices), workspace),
                data, new MonitorEditorWorkflow(), new PresetWorkflow(data.Presets),
                new UserSettingsWorkflow(data.Settings), new RestorePointWorkflow(data.RestorePoint),
                new SlideshowWorkflow(), workspace);
            model.UseSampleSession();
            var page = new MainPage(model);
            PrepareAsync = () => page.PrepareWorkspaceAsync(Scenario);
            if (Scenario is "workspace" or "default")
                BeginMotion = () => model.Editor.SelectMonitorCommand.Execute(model.Monitors[1]);
            return page;
        }
    }

    internal sealed class SampleDesktop(bool hasMonitors) : IMonitorDetector, IWallpaperApplier, IImageFilePicker
    {
        public Task<IReadOnlyList<MonitorSnapshot>> DetectAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<MonitorSnapshot>>(!hasMonitors ? Array.Empty<MonitorSnapshot>() : (MonitorSnapshot[])
            [
                new(new MonitorIdentity("studio", "Studio", 1, 2560, 1440, 0, 0),
                    "Studio", WallpaperSource.FromSolidColor("#C07F48")),
                new(new MonitorIdentity("portrait", "Portrait", 2, 1080, 1920, 2560, -240),
                    "Portrait", WallpaperSource.FromSolidColor("#85648E"))
            ]);

        public Task<ApplyResult> ApplyAsync(RenderedWallpaper wallpaper, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task<string?> PickImagePathAsync(CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task<string?> PickFolderPathAsync(CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}

namespace Waller.Native.App
{
    public sealed partial class MainPage
    {
        internal async Task PrepareWorkspaceAsync(string scenario)
        {
            await ViewModel.InitializeAsync();
            if (ViewModel.Monitors.Count != (scenario == "no-monitors" ? 0 : 2))
                throw new InvalidOperationException("The sample monitors did not load.");
            var presets = ViewModel.Presets;
            if (scenario is "presets" or "delete")
            {
                presets.NewName = "Studio";
                if (!await presets.SaveNewAsync())
                    throw new InvalidOperationException("The sample preset was not saved.");
            }

            // Flyouts need a visible window, so the same panels are laid out where they open.
            switch (scenario)
            {
                case "settings":
                    ShowPanel(new SettingsPanel { ViewModel = ViewModel }, HorizontalAlignment.Right);
                    break;
                case "save-as":
                case "presets":
                case "presets-empty":
                case "delete":
                    var panel = new PresetsPanel();
                    ShowPanel(panel, HorizontalAlignment.Left);
                    panel.ViewModel = presets;
                    await presets.RefreshAsync();
                    presets.IsNamingNew = scenario == "save-as";
                    if (scenario == "delete")
                        presets.RequestDelete(presets.Items.Single(item => item.IsPreset));
                    break;
            }

            UpdateLayout();
            await Task.Delay(700);
            Bindings.Update();
            UpdateLayout();
        }

        private void ShowPanel(UIElement panel, HorizontalAlignment side)
        {
            var frame = new Border
            {
                Child = panel,
                Padding = new Thickness(8),
                Margin = new Thickness(20, 50, side == HorizontalAlignment.Right ? 110 : 20, 0),
                HorizontalAlignment = side,
                VerticalAlignment = VerticalAlignment.Top,
                CornerRadius = (CornerRadius)Application.Current.Resources["OverlayCornerRadius"],
                Background = ThemeBrushes.Get("WallerRaisedBrush", ActualTheme),
            };
            Grid.SetRowSpan(frame, 2);
            ((Grid)Content).Children.Add(frame);
        }
    }
}

namespace Waller.Native.App.ViewModels
{
    public sealed partial class MainPageViewModel
    {
        // Let both Loaded and the capture host await the same synthetic session.
        // Skip the normal startup registration lookup and preset restoration.
        internal void UseSampleSession() => initializeTask = DetectAsync();
    }
}
