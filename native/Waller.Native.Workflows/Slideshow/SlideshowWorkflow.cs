using Waller.Native.Core.Models;

namespace Waller.Native.Workflows.Slideshow;

/// <summary>
/// Decides which Folder monitors must be re-applied because their rotation slot
/// changed. A Folder monitor rotates once it was applied (or resumed at startup);
/// unapplied edits and preset selections never reach Windows through rotation.
/// </summary>
public sealed class SlideshowWorkflow
{
    private readonly Dictionary<string, long> shownSlots = new(MonitorKeys.Comparer);
    private readonly HashSet<string> resumed = MonitorKeys.CreateSet();

    /// <summary>Starts rotation for every Folder monitor on the next check, without a user Apply.</summary>
    public void Resume(ActiveSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        foreach (var monitor in session.Monitors.Where(monitor => IsFolder(monitor.DesiredAssignment)))
        {
            resumed.Add(monitor.Monitor.Identity.MonitorKey);
            shownSlots.Remove(monitor.Monitor.Identity.MonitorKey);
        }
    }

    public bool HasRotatingMonitors(ActiveSession session) =>
        (session ?? throw new ArgumentNullException(nameof(session))).Monitors.Any(IsRunning);

    public IReadOnlyList<string> DueMonitorKeys(ActiveSession session, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(session);

        var due = new List<string>();
        foreach (var monitor in session.Monitors)
        {
            var key = monitor.Monitor.Identity.MonitorKey;
            if (!IsRunning(monitor))
            {
                shownSlots.Remove(key);
                continue;
            }

            var slot = WallpaperFolderRotation.Slot(RotatingAssignment(monitor).Source.IntervalMinutes, now);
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

    /// <summary>The applied Folder assignment, or the resumed one before its first Apply.</summary>
    internal static PresetAssignment RotatingAssignment(MonitorSession monitor) =>
        monitor.LastAppliedAssignment is { } applied && IsFolder(applied)
            ? applied
            : monitor.DesiredAssignment;

    private bool IsRunning(MonitorSession monitor) =>
        (monitor.LastAppliedAssignment is { } applied && IsFolder(applied))
        || (IsFolder(monitor.DesiredAssignment) && resumed.Contains(monitor.Monitor.Identity.MonitorKey));

    private static bool IsFolder(PresetAssignment assignment) =>
        assignment.Source.Kind == WallpaperSourceKind.Folder;
}
