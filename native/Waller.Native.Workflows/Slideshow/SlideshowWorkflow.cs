using Waller.Native.Core.Models;

namespace Waller.Native.Workflows.Slideshow;

/// <summary>
/// Decides which Folder monitors must be re-applied because their rotation slot
/// changed. A Folder monitor rotates once it was applied (or resumed at startup);
/// editing it to a Folder source alone does not touch Windows.
/// </summary>
public sealed class SlideshowWorkflow
{
    private readonly Dictionary<string, long> shownSlots = new(MonitorKeys.Comparer);
    private readonly Dictionary<string, PresetAssignment> resumed = new(MonitorKeys.Comparer);

    /// <summary>Starts rotation for every Folder monitor on the next check, without a user Apply.</summary>
    public void Resume(ActiveSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        foreach (var monitor in FolderMonitors(session))
        {
            resumed[monitor.Monitor.Identity.MonitorKey] = monitor.DesiredAssignment;
            shownSlots.Remove(monitor.Monitor.Identity.MonitorKey);
        }
    }

    public bool HasRotatingMonitors(ActiveSession session) =>
        FolderMonitors(session ?? throw new ArgumentNullException(nameof(session))).Any(IsRunning);

    public IReadOnlyList<string> DueMonitorKeys(ActiveSession session, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(session);

        var due = new List<string>();
        var pending = session.PendingMonitorKeys;
        foreach (var monitor in FolderMonitors(session))
        {
            var key = monitor.Monitor.Identity.MonitorKey;
            if (!IsRunning(monitor) || (pending.Contains(key) && !IsResuming(monitor)))
            {
                resumed.Remove(key);
                shownSlots.Remove(key);
                continue;
            }

            var slot = WallpaperFolderRotation.Slot(monitor.DesiredAssignment.Source.IntervalMinutes, now);
            var wasResumed = resumed.Remove(key);
            if (!shownSlots.TryGetValue(key, out var shown))
            {
                // A user Apply already rendered this slot; a resumed monitor still needs it.
                shownSlots[key] = slot;
                if (wasResumed)
                {
                    due.Add(key);
                }

                continue;
            }

            if (shown != slot)
            {
                shownSlots[key] = slot;
                due.Add(key);
            }
        }

        return due;
    }

    private bool IsRunning(MonitorSession monitor) =>
        monitor.LastAppliedAssignment == monitor.DesiredAssignment || IsResuming(monitor);

    private bool IsResuming(MonitorSession monitor) =>
        resumed.TryGetValue(monitor.Monitor.Identity.MonitorKey, out var assignment)
        && assignment == monitor.DesiredAssignment;

    private static IEnumerable<MonitorSession> FolderMonitors(ActiveSession session) =>
        session.Monitors.Where(monitor => monitor.DesiredAssignment.Source.Kind == WallpaperSourceKind.Folder);
}
