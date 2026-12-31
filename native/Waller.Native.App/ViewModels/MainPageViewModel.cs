using CommunityToolkit.Mvvm.ComponentModel;
using Waller.Native.App.Platform;
using Waller.Native.Core.Models;
using Waller.Native.Core.Windows;
using Waller.Native.Workflows.Apply;
using Waller.Native.Workflows.MonitorEditing;
using Waller.Native.Workflows.Presets;
using Waller.Native.Workflows.Settings;
using Waller.Native.Workflows.Shell;
using Waller.Native.Workflows.Slideshow;

namespace Waller.Native.App.ViewModels;

public sealed partial class MainPageViewModel : ObservableObject
{
    private readonly IMonitorDetector primaryMonitorDetector;
    private readonly IMonitorDetector fallbackMonitorDetector;
    private readonly WallerLocalDataStores localData;
    private readonly UserSettingsWorkflow userSettings;
    private readonly RestorePointWorkflow restorePoints;
    private readonly IShellWorkspace workspace;

    internal MainPageViewModel(WallerAppServices services)
        : this(
            services.PrimaryMonitorDetector,
            services.FallbackMonitorDetector,
            services.ImageFilePicker,
            services.Apply,
            services.LocalData,
            services.MonitorEditor,
            services.Presets,
            services.UserSettings,
            services.RestorePoints,
            services.Slideshow,
            services.Workspace)
    {
    }

    internal MainPageViewModel(
        IMonitorDetector primaryMonitorDetector,
        IMonitorDetector fallbackMonitorDetector,
        IImageFilePicker imageFilePicker,
        ApplyWorkflow applyWorkflow,
        WallerLocalDataStores localData,
        MonitorEditorWorkflow monitorEditorWorkflow,
        PresetWorkflow presetWorkflow,
        UserSettingsWorkflow userSettings,
        RestorePointWorkflow restorePoints,
        SlideshowWorkflow slideshow,
        IShellWorkspace workspace)
    {
        ArgumentNullException.ThrowIfNull(primaryMonitorDetector);
        ArgumentNullException.ThrowIfNull(fallbackMonitorDetector);
        ArgumentNullException.ThrowIfNull(imageFilePicker);
        ArgumentNullException.ThrowIfNull(applyWorkflow);
        ArgumentNullException.ThrowIfNull(localData);
        ArgumentNullException.ThrowIfNull(monitorEditorWorkflow);
        ArgumentNullException.ThrowIfNull(presetWorkflow);
        ArgumentNullException.ThrowIfNull(userSettings);
        ArgumentNullException.ThrowIfNull(restorePoints);
        ArgumentNullException.ThrowIfNull(slideshow);
        ArgumentNullException.ThrowIfNull(workspace);

        this.primaryMonitorDetector = primaryMonitorDetector;
        this.fallbackMonitorDetector = fallbackMonitorDetector;
        this.localData = localData;
        this.userSettings = userSettings;
        this.restorePoints = restorePoints;
        this.workspace = workspace;
        Apply = new ApplyViewModel(
            applyWorkflow,
            restorePoints,
            slideshow,
            workspace,
            () => Text,
            Report,
            ShowApplyProgress,
            RefreshSession);
        Editor = new MonitorEditorViewModel(
            monitorEditorWorkflow,
            imageFilePicker,
            workspace,
            Monitors,
            () => Text,
            Report,
            RefreshSession);
        Presets = new PresetsViewModel(
            presetWorkflow,
            userSettings,
            workspace,
            () => Text,
            Report,
            RefreshSession,
            MayDiscardChangesAsync);
    }

    private ActiveSession ActiveSession => workspace.ActiveSession;

    public ApplyViewModel Apply { get; }

    public MonitorEditorViewModel Editor { get; }

    public PresetsViewModel Presets { get; }
}
