namespace Waybill.Harness;

/// <summary>
/// When a trial's fault happened, written as faults.json, all on the clock of the Docker machine, which k6 runs on as well. FS1 and FS2
/// are injected and removed by k6 itself; FS3 is a kill by the harness, which k6 asks for, and the times are Docker's.
/// </summary>
public sealed record FaultRecord
{
    public required string Fault { get; init; }

    /// <summary>FS1 and FS2: when the change that started the fault returned. FS3: when k6 asked for the kill.</summary>
    public DateTimeOffset? InjectedAt { get; init; }

    /// <summary>FS1 and FS2: when the reset that ended the fault returned.</summary>
    public DateTimeOffset? RemovedAt { get; init; }

    /// <summary>FS3: the container whose process was killed.</summary>
    public string? Container { get; init; }

    /// <summary>FS3: when the killed process exited.</summary>
    public DateTimeOffset? ExitedAt { get; init; }

    /// <summary>FS3: when the container started again.</summary>
    public DateTimeOffset? RestartedAt { get; init; }

    /// <summary>FS3: when the first health check after the restart passed. The tags check every 5 s, so this is coarse; recovery is
    /// measured from the requests (§4).</summary>
    public DateTimeOffset? HealthyAt { get; init; }
}
