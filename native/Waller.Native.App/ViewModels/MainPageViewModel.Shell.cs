using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Waller.Native.Core.Models;
using Waller.Native.Core.Sessions;

namespace Waller.Native.App.ViewModels;

public sealed partial class MainPageViewModel
{
    private Task? initializeTask;

    public ObservableCollection<MonitorTileViewModel> Monitors { get; } = [];

    public ObservableCollection<MissingMonitorRowViewModel> MissingMonitors { get; } = [];

    /// <summary>The last thing worth telling. A new instance each time, so the same text is told twice.</summary>
    [ObservableProperty]
    public partial Notice? Notice { get; private set; }

    /// <summary>Waller looked for monitors, so an empty stage is a fact and not a wait.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoMonitors))]
    public partial bool HasDetected { get; private set; }

    public bool HasNoMonitors => HasDetected && Monitors.Count == 0;

    public bool HasMissingMonitors => MissingMonitors.Count > 0;

    public bool CanEditSession => workspace.CanEditSession;

    /// <summary>Asks before unsaved and unapplied edits are lost; set by the page, which can show a dialog.</summary>
    internal Func<Task<bool>>? ConfirmDiscardChanges { get; set; }

    /// <summary>Runs once, whether the page loads or Waller started hidden in the tray.</summary>
    public Task InitializeAsync() => initializeTask ??= InitializeOnceAsync();

    private async Task InitializeOnceAsync()
    {
        await LoadSettingsAsync();
        await LoadStartWithWindowsAsync();
        await DetectAsync();
        if (await Presets.OpenRotatingPresetAsync())
        {
            Apply.ResumeSlideshow();
        }

        await Presets.RefreshAsync();
    }

    internal void Report(string text, NoticeTone tone) => Notice = new Notice(text, tone);

    internal void DismissNotice() => Notice = null;

    internal void ReportInitializationFailure() => Report(Text.StartupFailed, NoticeTone.Error);

    [RelayCommand]
    private async Task DetectMonitors()
    {
        if (!CanEditSession || !await MayDiscardChangesAsync())
        {
            return;
        }

        await DetectAsync();
        await Presets.RefreshAsync();
        Report(
            Monitors.Count switch
            {
                0 => Text.NoMonitorsDetected,
                1 => Text.MonitorsDetectedOne,
                _ => Text.Format(Text.MonitorsDetectedFormat, Monitors.Count),
            },
            NoticeTone.Info);
    }

    [RelayCommand]
    private async Task RestorePrevious()
    {
        if (!CanEditSession || !await MayDiscardChangesAsync())
        {
            return;
        }

        var restored = await restorePoints.RestoreSessionAsync(ActiveSession);
        if (restored is null)
        {
            Report(Text.NothingToRestore, NoticeTone.Info);
            return;
        }

        Presets.Forget();
        workspace.ReplaceActiveSession(restored);
        RefreshSession(followsPointer: false);
        if (!ActiveSession.HasPendingChanges)
        {
            Report(Text.AlreadyRestored, NoticeTone.Info);
            return;
        }

        await Apply.ApplyPendingCommand.ExecuteAsync(null);
    }

    private async Task DetectAsync()
    {
        var result = await CurrentSessionLoader.LoadAsync(primaryMonitorDetector, fallbackMonitorDetector);
        Presets.Forget();
        workspace.ReplaceActiveSession(result.Session);
        RefreshSession(followsPointer: false);
        HasDetected = true;
    }

    /// <summary>Edits that are neither on the desktop nor in a preset exist only here.</summary>
    internal bool HasUnprotectedChanges => ActiveSession.HasUnsavedPresetChanges && ActiveSession.HasPendingChanges;

    internal async Task<bool> MayDiscardChangesAsync() =>
        !HasUnprotectedChanges
        || ConfirmDiscardChanges is not { } confirm
        || await confirm();

    /// <summary>Brings every tile in line with the session. Tiles stay the same objects, so views can animate.</summary>
    private void RefreshSession(bool followsPointer)
    {
        var session = ActiveSession;
        var pending = session.PendingMonitorKeys;
        var spanArea = MonitorBounds.SpanArea(session.Monitors);
        for (var index = 0; index < session.Monitors.Count; index++)
        {
            var monitor = session.Monitors[index];
            var key = monitor.Monitor.Identity.MonitorKey;
            var current = Monitors.Skip(index).FirstOrDefault(tile => MonitorKeys.Equals(tile.MonitorKey, key));
            if (current is null)
            {
                current = new MonitorTileViewModel(monitor, Text);
                Monitors.Insert(index, current);
            }
            else if (Monitors.IndexOf(current) is var from && from != index)
            {
                Monitors.Move(from, index);
            }

            if (!Apply.IsApplying)
            {
                current.Progress = null;
            }

            current.Update(monitor, spanArea, pending.Contains(key), Text, followsPointer);
        }

        while (Monitors.Count > session.Monitors.Count)
        {
            Monitors.RemoveAt(Monitors.Count - 1);
        }

        RefreshMissingMonitors(session.MissingAssignments);
        Editor.Select(Monitors.FirstOrDefault(tile => ReferenceEquals(tile, Editor.SelectedMonitor)) ?? Monitors.FirstOrDefault());
        RefreshSurface();
    }

    private void RefreshMissingMonitors(IReadOnlyList<PresetAssignment> assignments)
    {
        if (MissingMonitors.Select(row => row.Assignment).SequenceEqual(assignments))
        {
            return;
        }

        MissingMonitors.Clear();
        foreach (var assignment in assignments)
        {
            MissingMonitors.Add(new MissingMonitorRowViewModel(assignment));
        }

        OnPropertyChanged(nameof(HasMissingMonitors));
    }

    private void RefreshSurface()
    {
        foreach (var row in MissingMonitors)
        {
            row.Update(Text, Editor.SelectedMonitor);
        }

        OnPropertyChanged(nameof(HasNoMonitors));
        OnPropertyChanged(nameof(CanEditSession));
        Apply.Refresh();
        Editor.Refresh();
        Presets.Refresh();
    }

    private void ShowApplyProgress(ApplyProgress progress)
    {
        if (Monitors.FirstOrDefault(tile => tile.MonitorKey == progress.MonitorKey) is { } tile)
        {
            tile.Progress = progress.Status;
        }
    }
}
