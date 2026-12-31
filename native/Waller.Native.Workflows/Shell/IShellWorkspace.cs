using Waller.Native.Core.Models;

namespace Waller.Native.Workflows.Shell;

public interface IShellWorkspace
{
    ActiveSession ActiveSession { get; }

    bool IsApplyActive { get; }

    bool CanEditSession { get; }

    void ReplaceActiveSession(ActiveSession session);

    ApplyLease BeginApply();
}
