using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Waller.Native.Core.Models;
using Waller.Native.Core.Sessions;
using Waller.Native.Workflows.Apply;
using Waller.Native.Workflows.Shell;
using Waller.Native.Workflows.Slideshow;

namespace Waller.Native.App.ViewModels;

public sealed partial class ApplyViewModel : ObservableObject
{
    private readonly ApplyWorkflow workflow;
    private readonly RestorePointWorkflow restorePoints;
    private readonly SlideshowWorkflow slideshow;
    private readonly IShellWorkspace workspace;
    private readonly Func<LocalizedText> text;
    private readonly Action<string, NoticeTone> report;
    private readonly Action<ApplyProgress> showProgress;
    private readonly Action<bool> refreshSession;

    internal ApplyViewModel(
        ApplyWorkflow workflow,
        RestorePointWorkflow restorePoints,
        SlideshowWorkflow slideshow,
        IShellWorkspace workspace,
        Func<LocalizedText> text,
        Action<string, NoticeTone> report,
        Action<ApplyProgress> showProgress,
        Action<bool> refreshSession)
    {
        ArgumentNullException.ThrowIfNull(workflow);
        ArgumentNullException.ThrowIfNull(restorePoints);
        ArgumentNullException.ThrowIfNull(slideshow);
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(showProgress);
        ArgumentNullException.ThrowIfNull(refreshSession);
        this.workflow = workflow;
        this.restorePoints = restorePoints;
        this.slideshow = slideshow;
        this.workspace = workspace;
        this.text = text;
        this.report = report;
        this.showProgress = showProgress;
        this.refreshSession = refreshSession;
    }

    public LocalizedText Text => text();

    public bool IsApplying => workspace.IsApplyActive;

    public bool CanApply => !IsApplying && workspace.ActiveSession.HasPendingChanges;

    public string ApplyHint
    {
        get
        {
            var count = workspace.ActiveSession.PendingMonitorKeys.Count;
            return count switch
            {
                0 => Text.NoChanges,
                1 => Text.ApplyOne,
                _ => Text.Format(Text.ApplyManyFormat, count),
            };
        }
    }

    /// <summary>True while a Folder monitor rotates, so closing the window keeps Waller in the tray.</summary>
    public bool IsSlideshowRunning => slideshow.HasRotatingMonitors(workspace.ActiveSession);

    /// <summary>Continues rotation for Folder monitors loaded at startup, without a user Apply.</summary>
    public void ResumeSlideshow() => slideshow.Resume(workspace.ActiveSession);

    /// <summary>Applies Folder monitors whose rotation slot changed. Called by a timer.</summary>
    public async Task AdvanceSlideshowAsync(DateTimeOffset now)
    {
        if (IsApplying)
        {
            return;
        }

        foreach (var monitorKey in slideshow.DueMonitorKeys(workspace.ActiveSession, now))
        {
            await RunAsync(ApplyWorkflowRequest.MonitorReadySource(monitorKey), isRotation: true);
        }
    }

    [RelayCommand]
    private async Task ApplyPending()
    {
        if (CanApply)
        {
            await RunAsync(ApplyWorkflowRequest.PendingReadySources());
        }
    }

    [RelayCommand]
    private async Task ApplyMonitor(MonitorTileViewModel? monitor)
    {
        if (!IsApplying && monitor is not null)
        {
            await RunAsync(ApplyWorkflowRequest.MonitorReadySource(monitor.MonitorKey));
        }
    }

    [RelayCommand]
    private void CancelApply() => workflow.Cancel();

    /// <summary>The session, the language or a running Apply changed.</summary>
    internal void Refresh() => OnPropertyChanged(string.Empty);

    private async Task RunAsync(ApplyWorkflowRequest request, bool isRotation = false)
    {
        if (!isRotation)
        {
            await restorePoints.CaptureAsync(workspace.ActiveSession);
        }

        var run = workflow.RunAsync(request, isRotation ? null : ShowProgress);
        refreshSession(false);
        var outcome = await run;
        if (outcome.Result is { } result)
        {
            workspace.ReplaceActiveSession(result.Session);
        }

        refreshSession(false);
        Present(outcome);
    }

    private void ShowProgress(ApplyProgress progress)
    {
        showProgress(progress);
        if (progress.Status is MonitorApplyStatus.Applying or MonitorApplyStatus.Applied)
        {
            report(
                Text.Format(
                    progress.Status == MonitorApplyStatus.Applied ? Text.AppliedFormat : Text.ApplyingFormat,
                    progress.MonitorName),
                NoticeTone.Quiet);
        }
    }

    private void Present(ApplyWorkflowResult outcome)
    {
        switch (outcome.Status)
        {
            case ApplyWorkflowStatus.Completed when outcome.Result is { Failed: 0, Skipped: 0 }:
            case ApplyWorkflowStatus.AlreadyRunning:
                break;
            case ApplyWorkflowStatus.Completed:
                report(FirstProblem(outcome.Result!.Session), NoticeTone.Error);
                break;
            case ApplyWorkflowStatus.Cancelled:
                report(Text.ApplyCancelled, NoticeTone.Info);
                break;
            case ApplyWorkflowStatus.UnexpectedFailure:
                report(Text.ApplyUnexpectedFailure, NoticeTone.Error);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(outcome), outcome.Status, "Apply outcome is not supported.");
        }
    }

    private string FirstProblem(ActiveSession session)
    {
        var monitor = session.Monitors.FirstOrDefault(candidate =>
            candidate.ApplyStatus == MonitorApplyStatus.Error
            || WallpaperSourceFiles.IsMissingImageFile(candidate.DesiredAssignment.Source));
        return monitor is null
            ? Text.ApplyFailed
            : Text.Format(
                Text.MonitorProblemFormat,
                monitor.Monitor.DisplayName,
                Text.ApplyError(monitor.ApplyStatus == MonitorApplyStatus.Error
                    ? monitor.ApplyError
                    : ApplyErrorCodes.MissingImageSource));
    }
}
