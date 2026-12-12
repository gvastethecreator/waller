// From the repository root, run .agents/skills/winui-ui-testing/scripts/Capture-WinUI.ps1
// -Project native/Waller.Native.App/Waller.Native.App.csproj -Fixture scripts/ui-capture/Waller.cs
// -Scenario workspace -Width 1240 -Height 790 -Theme dark -Output .scratch/ui-capture/workspace.png
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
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
            if (Scenario is not ("default" or "workspace" or "settings" or "save-as" or "presets" or "presets-empty" or "delete"))
                throw new ArgumentException($"Unknown scenario: {Scenario}");

            var data = WallerLocalDataStores.Create(DataDirectory);
            var devices = new SampleDesktop();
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
                BeginMotion = () => model.Editor.SelectedMonitor = model.Monitors[1];
            return page;
        }
    }

    internal sealed class SampleDesktop : IMonitorDetector, IWallpaperApplier, IImageFilePicker
    {
        public Task<IReadOnlyList<MonitorSnapshot>> DetectAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<MonitorSnapshot>>(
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
            // Modal focus handlers can show the hidden window.
            ViewModel.PropertyChanged -= OnViewModelPropertyChanged;
            ViewModel.Presets.PropertyChanged -= OnPresetsPropertyChanged;
            await ViewModel.InitializeAsync();
            if (ViewModel.Monitors.Count != 2)
                throw new InvalidOperationException("The sample monitors did not load.");
            await ViewModel.Presets.RefreshAsync(null);
            Bindings.Update();

            // Hidden windows have no scrolling viewport to realize virtualized rows.
            var workspace = ((Grid)Content).Children.OfType<MonitorWorkspace>().Single();
            var list = (ListView)workspace.FindName("MonitorList");
            await ShowRowsAsync(list, ViewModel.Monitors.Count);

            var presets = ViewModel.Presets;
            if (scenario == "settings")
                ViewModel.OpenSettingsCommand.Execute(null);
            if (scenario is "save-as" or "presets" or "delete")
            {
                presets.SaveAsCommand.Execute(null);
                presets.SaveAsPresetNameDraft = "Studio";
                if (scenario != "save-as")
                    await presets.ConfirmSaveAsCommand.ExecuteAsync(null);
            }
            if (scenario is "presets" or "presets-empty" or "delete")
            {
                await presets.ManagePresetsCommand.ExecuteAsync(null);
                if (scenario != "presets-empty")
                    await ShowRowsAsync((ListView)ManagePresetsModal.FindName("ManagePresetList"), 1);
                if (scenario == "delete")
                    presets.RequestDeleteManagedPresetCommand.Execute(null);
            }
            bool ready = scenario switch
            {
                "save-as" => presets.IsSaveAsOpen,
                "settings" => ViewModel.IsSettingsOpen,
                "presets" or "presets-empty" => presets.IsManagePresetsOpen,
                "delete" => presets.IsDeleteConfirmationOpen,
                _ => !ViewModel.IsAnyModalOpen
            };
            if (!ready) throw new InvalidOperationException($"Failed to open {scenario}.");
            UpdateLayout();
        }

        private async Task ShowRowsAsync(ListView list, int count)
        {
            list.ItemContainerTransitions = [];
            list.ItemsPanel = (ItemsPanelTemplate)XamlReader.Load(
                """<ItemsPanelTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"><StackPanel/></ItemsPanelTemplate>""");
            await Task.Yield();
            UpdateLayout();
            for (int index = 0; index < count; index++)
                if (list.ContainerFromIndex(index) is not ListViewItem { ActualHeight: > 0 })
                    throw new InvalidOperationException($"List row {index} was not rendered.");
        }
    }
}

namespace Waller.Native.App.ViewModels
{
    public sealed partial class MainPageViewModel
    {
        // Let both Loaded and the capture host await the same synthetic session.
        // Skip the normal startup registration lookup and preset restoration.
        internal void UseSampleSession() =>
            initializeTask = LoadCurrentSessionAsync(shellText.LoadedCurrentSetup);
    }
}
