using Waller.Native.Core.Models;

namespace Waller.Native.Workflows.Shell;

public sealed class ShellWorkspace : IShellWorkspace
{
    private readonly object gate = new();
    private ActiveSession activeSession;
    private ApplyLease? activeApplyLease;

    public ShellWorkspace(ActiveSession activeSession)
    {
        ArgumentNullException.ThrowIfNull(activeSession);
        this.activeSession = activeSession;
    }

    public ActiveSession ActiveSession
    {
        get
        {
            lock (gate)
            {
                return activeSession;
            }
        }
    }

    public bool IsApplyActive
    {
        get
        {
            lock (gate)
            {
                return activeApplyLease is not null;
            }
        }
    }

    public bool CanEditSession => !IsApplyActive;

    public void ReplaceActiveSession(ActiveSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        lock (gate)
        {
            activeSession = session;
        }
    }

    public ApplyLease BeginApply()
    {
        lock (gate)
        {
            if (activeApplyLease is not null)
            {
                throw new InvalidOperationException("An Apply lease is already active.");
            }

            activeApplyLease = new ApplyLease(this);
            return activeApplyLease;
        }
    }

    internal void ReleaseApply(ApplyLease lease)
    {
        ArgumentNullException.ThrowIfNull(lease);
        lock (gate)
        {
            if (!ReferenceEquals(activeApplyLease, lease))
            {
                throw new InvalidOperationException("The Apply lease does not belong to this workspace.");
            }

            activeApplyLease = null;
        }
    }
}
