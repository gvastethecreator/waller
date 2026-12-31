using Waller.Native.Core.Models;

namespace Waller.Native.Core.Sessions;

public delegate void ApplyProgressHandler(ApplyProgress progress);

public sealed record ApplyProgress
{
    private MonitorApplyStatus status;

    public ApplyProgress(
        int Completed,
        int Total,
        string MonitorName,
        MonitorApplyStatus Status,
        string? MonitorKey = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(Completed);
        ArgumentOutOfRangeException.ThrowIfNegative(Total);
        if (Completed > Total)
        {
            throw new ArgumentOutOfRangeException(nameof(Completed), "Completed cannot exceed Total.");
        }

        this.Completed = Completed;
        this.Total = Total;
        this.MonitorName = MonitorDisplayName.Normalize(MonitorName, nameof(MonitorName));
        this.Status = Status;
        this.MonitorKey = MonitorKey;
    }

    public int Completed { get; }

    public int Total { get; }

    public string MonitorName { get; }

    public string? MonitorKey { get; }

    public MonitorApplyStatus Status
    {
        get => status;
        init
        {
            status = DefinedEnumValue.Require(
                value,
                nameof(value),
                "Monitor apply status is invalid.");
        }
    }
}
