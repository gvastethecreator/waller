using Waller.Native.Core.Models;

namespace Waller.Native.Workflows.Apply;

public enum ApplyWorkflowTarget
{
    AllReadySources,
    MonitorReadySource,
    MonitorRotation,
}

public sealed record ApplyWorkflowRequest
{
    private ApplyWorkflowRequest(ApplyWorkflowTarget target, string? monitorKey)
    {
        Target = DefinedEnumValue.Require(target, nameof(target), "Apply target is not supported.");
        MonitorKey = target == ApplyWorkflowTarget.AllReadySources
            ? null
            : MonitorKeys.Require(monitorKey ?? string.Empty, nameof(monitorKey));
    }

    public ApplyWorkflowTarget Target { get; }

    public string? MonitorKey { get; }

    public static ApplyWorkflowRequest AllReadySources() =>
        new(ApplyWorkflowTarget.AllReadySources, monitorKey: null);

    public static ApplyWorkflowRequest MonitorReadySource(string monitorKey) =>
        new(ApplyWorkflowTarget.MonitorReadySource, monitorKey);

    /// <summary>Folder rotation: renders what the monitor already rotates, leaving unapplied edits alone.</summary>
    public static ApplyWorkflowRequest MonitorRotation(string monitorKey) =>
        new(ApplyWorkflowTarget.MonitorRotation, monitorKey);
}
