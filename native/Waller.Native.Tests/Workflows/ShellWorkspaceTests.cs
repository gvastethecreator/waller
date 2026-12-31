using Waller.Native.Core.Models;
using Waller.Native.Workflows.Shell;

namespace Waller.Native.Tests.Workflows;

public sealed class ShellWorkspaceTests
{
    [Fact]
    public void ReplaceActiveSession_ExposesReplacement()
    {
        var workspace = CreateWorkspace();
        var replacement = ActiveSession.FromMonitors([]);

        workspace.ReplaceActiveSession(replacement);

        Assert.Same(replacement, workspace.ActiveSession);
    }

    [Fact]
    public void ApplyLease_IsExclusiveAndReleasesOnDispose()
    {
        var workspace = CreateWorkspace();
        using var firstLease = workspace.BeginApply();

        Assert.True(workspace.IsApplyActive);
        Assert.Throws<InvalidOperationException>(() => workspace.BeginApply());

        firstLease.Dispose();
        using var secondLease = workspace.BeginApply();

        Assert.True(workspace.IsApplyActive);
    }

    [Fact]
    public void ApplyLease_CancelRequestsItsToken()
    {
        var workspace = CreateWorkspace();
        using var lease = workspace.BeginApply();

        lease.Cancel();

        Assert.True(lease.IsCancellationRequested);
        Assert.True(lease.Token.IsCancellationRequested);
    }

    [Fact]
    public void SessionIsLockedWhileApplying()
    {
        var workspace = CreateWorkspace();
        Assert.True(workspace.CanEditSession);

        using var lease = workspace.BeginApply();

        Assert.False(workspace.CanEditSession);
    }

    private static ShellWorkspace CreateWorkspace() =>
        new(ActiveSession.FromMonitors([]));
}
