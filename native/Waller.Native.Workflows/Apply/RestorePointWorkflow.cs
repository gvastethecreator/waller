using Waller.Native.Core.Models;
using Waller.Native.Core.Presets;

namespace Waller.Native.Workflows.Apply;

public sealed class RestorePointWorkflow(RestorePointStore store)
{
    private readonly PresetMatcher matcher = new();

    /// <summary>Records what is on screen now; call before a user Apply.</summary>
    public async Task<bool> CaptureAsync(ActiveSession session, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (session.Monitors.Count == 0)
        {
            return false;
        }

        try
        {
            await store.SaveAsync(session, cancellationToken);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>The session with the saved wallpapers queued as pending changes, or null when none was saved.</summary>
    public async Task<ActiveSession?> RestoreSessionAsync(ActiveSession session, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);

        var restorePoint = await store.LoadAsync(cancellationToken);
        return restorePoint is null
            ? null
            : matcher.ApplyPreset(session, restorePoint) with
            {
                BasedOnPreset = null,
                MissingAssignments = [],
            };
    }
}
