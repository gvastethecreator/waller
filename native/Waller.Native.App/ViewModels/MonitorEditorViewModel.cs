using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Waller.Native.App.Platform;
using Waller.Native.Core.Models;
using Waller.Native.Workflows.MonitorEditing;
using Waller.Native.Workflows.Shell;

namespace Waller.Native.App.ViewModels;

/// <summary>Changes the wallpaper of the selected monitor. Nothing reaches Windows until Apply.</summary>
public sealed partial class MonitorEditorViewModel : ObservableObject
{
    private static readonly int[] Intervals = [1, 5, 15, 30, 60, 180, 720, 1440];

    private readonly MonitorEditorWorkflow workflow;
    private readonly IImageFilePicker imageFilePicker;
    private readonly IShellWorkspace workspace;
    private readonly ObservableCollection<MonitorTileViewModel> monitors;
    private readonly Func<LocalizedText> text;
    private readonly Action<string, NoticeTone> report;
    private readonly Action<bool> refreshSession;

    internal MonitorEditorViewModel(
        MonitorEditorWorkflow workflow,
        IImageFilePicker imageFilePicker,
        IShellWorkspace workspace,
        ObservableCollection<MonitorTileViewModel> monitors,
        Func<LocalizedText> text,
        Action<string, NoticeTone> report,
        Action<bool> refreshSession)
    {
        ArgumentNullException.ThrowIfNull(workflow);
        ArgumentNullException.ThrowIfNull(imageFilePicker);
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(monitors);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(refreshSession);
        this.workflow = workflow;
        this.imageFilePicker = imageFilePicker;
        this.workspace = workspace;
        this.monitors = monitors;
        this.text = text;
        this.report = report;
        this.refreshSession = refreshSession;
    }

    [ObservableProperty]
    public partial MonitorTileViewModel? SelectedMonitor { get; private set; }

    public LocalizedText Text => text();

    public bool CanEdit => workspace.CanEditSession && SelectedMonitor is not null;

    public bool IsImage => Source?.Kind == WallpaperSourceKind.Image;

    public bool IsFolder => Source?.Kind == WallpaperSourceKind.Folder;

    public bool IsColor => Source?.Kind is WallpaperSourceKind.SolidColor or WallpaperSourceKind.Empty;

    public bool ShowsFit => IsImage || IsFolder;

    /// <summary>There is something to undo: the picture was moved away from the center.</summary>
    public bool ShowsRecenter => ShowsFit
        && Placement is { FitMode: not WallpaperFitMode.Tile and not WallpaperFitMode.Stretch } placement
        && (placement.Anchor != WallpaperAnchor.Center || placement.OffsetXPercent != 0 || placement.OffsetYPercent != 0);

    public bool ShowsApplyOnlyThis => SelectedMonitor?.IsPending == true && monitors.Count(monitor => monitor.IsPending) > 1;

    public string FitLabel => Text.FitMode(Placement?.FitMode ?? WallpaperFitMode.Cover);

    public string IntervalLabel => Text.Interval(Interval);

    public string ImageHint => IsImage ? Hint(Text.ChooseImage) : Text.ChooseImage;

    public string FolderHint => IsFolder ? Hint(Text.ChooseFolder) : Text.ChooseFolder;

    public string ColorHint => IsColor ? Hint(Text.ChooseColor) : Text.ChooseColor;

    public string ColorHexValue => Source?.ColorHex ?? ColorHex.Black;

    public WallpaperFitMode Fit => Placement?.FitMode ?? WallpaperFitMode.Cover;

    public int Interval => WallpaperFolderRotation.ClampInterval(Source?.IntervalMinutes ?? 0);

    /// <summary>Span needs more than one monitor to mean anything.</summary>
    public IReadOnlyList<OptionItem<WallpaperFitMode>> FitOptions => Enum.GetValues<WallpaperFitMode>()
        .Where(fit => fit != WallpaperFitMode.Span || monitors.Count > 1 || Fit == WallpaperFitMode.Span)
        .Select(fit => new OptionItem<WallpaperFitMode>(fit, Text.FitMode(fit)))
        .ToArray();

    public IReadOnlyList<OptionItem<int>> IntervalOptions => Intervals
        .Append(Interval)
        .Distinct()
        .Order()
        .Select(minutes => new OptionItem<int>(minutes, Text.Interval(minutes)))
        .ToArray();

    private WallpaperSource? Source => SelectedMonitor?.Assignment.Source;

    private WallpaperPlacement? Placement => SelectedMonitor?.Assignment.Placement;

    [RelayCommand]
    private void SelectMonitor(MonitorTileViewModel? monitor)
    {
        if (monitor is not null)
        {
            Select(monitor);
        }
    }

    [RelayCommand]
    private async Task ChooseImage()
    {
        if (CanEdit && await imageFilePicker.PickImagePathAsync() is { Length: > 0 } path)
        {
            UseImage(path);
        }
    }

    [RelayCommand]
    private async Task ChooseFolder()
    {
        if (CanEdit && await imageFilePicker.PickFolderPathAsync() is { Length: > 0 } path)
        {
            UseFolder(path);
        }
    }

    /// <summary>Makes a file or folder dropped on a monitor its wallpaper.</summary>
    public void Drop(MonitorTileViewModel monitor, string? path)
    {
        ArgumentNullException.ThrowIfNull(monitor);
        if (!workspace.CanEditSession || string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        Select(monitor);
        if (Directory.Exists(path))
        {
            UseFolder(path);
        }
        else
        {
            UseImage(path);
        }
    }

    /// <summary>A color is for one monitor, so it takes the monitor out of a shared Span picture.</summary>
    public void UseColor(string colorHex) => Change(draft => draft with
    {
        SourceKind = WallpaperSourceKind.SolidColor,
        ColorHex = colorHex,
        FitMode = draft.FitMode == WallpaperFitMode.Span ? WallpaperFitMode.Cover : draft.FitMode,
    });

    internal void ReportInvalidColor() => report(Text.InvalidColor, NoticeTone.Error);

    public void UseFit(WallpaperFitMode fit) => Change(draft => Centered(draft) with { FitMode = fit });

    public void UseInterval(int minutes) => Change(draft => draft with { IntervalMinutes = minutes });

    [RelayCommand]
    private void Recenter() => Change(Centered);

    /// <summary>Moves the picture on a monitor, while dragging it or with the arrow keys.</summary>
    public void Place(MonitorTileViewModel monitor, WallpaperPlacement placement, bool followsPointer)
    {
        ArgumentNullException.ThrowIfNull(monitor);
        ArgumentNullException.ThrowIfNull(placement);
        if (!workspace.CanEditSession)
        {
            return;
        }

        Select(monitor);
        Change(
            draft => draft with
            {
                Anchor = placement.Anchor,
                OffsetXPercent = placement.OffsetXPercent,
                OffsetYPercent = placement.OffsetYPercent,
            },
            followsPointer);
    }

    [RelayCommand]
    private void ForgetMissingMonitor(MissingMonitorRowViewModel? monitor)
    {
        if (workspace.CanEditSession && monitor is not null)
        {
            Present(workflow.ForgetDisconnected(workspace.ActiveSession, monitor.Assignment.SavedMonitor.MonitorKey));
        }
    }

    [RelayCommand]
    private void UseMissingMonitor(MissingMonitorRowViewModel? monitor)
    {
        if (CanEdit && monitor is not null)
        {
            Present(workflow.ReassignDisconnected(
                workspace.ActiveSession,
                monitor.Assignment.SavedMonitor.MonitorKey,
                SelectedMonitor!.MonitorKey));
        }
    }

    internal void Select(MonitorTileViewModel? monitor)
    {
        foreach (var tile in monitors)
        {
            tile.IsSelected = ReferenceEquals(tile, monitor);
        }

        if (!ReferenceEquals(SelectedMonitor, monitor))
        {
            SelectedMonitor = monitor;
            Refresh();
        }
    }

    /// <summary>The selected monitor, the session or the language changed.</summary>
    internal void Refresh() => OnPropertyChanged(string.Empty);

    private void UseImage(string path)
    {
        if (WallpaperSourcePath.TryNormalizeImagePath(path, out var normalized))
        {
            Change(draft => Centered(draft) with { SourceKind = WallpaperSourceKind.Image, ImagePath = normalized });
        }
        else
        {
            report(Text.UnsupportedImage, NoticeTone.Error);
        }
    }

    private void UseFolder(string path) =>
        Change(draft => Centered(draft) with { SourceKind = WallpaperSourceKind.Folder, FolderPath = path });

    private static MonitorEditorDraft Centered(MonitorEditorDraft draft) => draft with
    {
        Anchor = WallpaperAnchor.Center,
        OffsetXPercent = 0,
        OffsetYPercent = 0,
    };

    private void Change(Func<MonitorEditorDraft, MonitorEditorDraft> change, bool followsPointer = false)
    {
        if (CanEdit
            && workflow.Select(workspace.ActiveSession, SelectedMonitor!.MonitorKey).TryGetDraft(out var draft))
        {
            Present(
                workflow.Update(workspace.ActiveSession, SelectedMonitor.MonitorKey, change(draft)),
                followsPointer);
        }
    }

    private void Present(MonitorEditorResult result, bool followsPointer = false)
    {
        ArgumentNullException.ThrowIfNull(result);
        if (result.TryGetUpdatedSession(out var updated))
        {
            workspace.ReplaceActiveSession(updated);
            refreshSession(followsPointer);
            return;
        }

        switch (result.Status)
        {
            case MonitorEditorStatus.Unchanged:
                break;
            case MonitorEditorStatus.ImageMissing:
                report(Text.MissingImage, NoticeTone.Error);
                break;
            default:
                report(Text.CheckValue, NoticeTone.Error);
                break;
        }
    }

    private string Hint(string action) => $"{Text.Source(Source!)}{Environment.NewLine}{action}";
}
