using System.Text.Json.Serialization;

namespace Waybill.Harness;

/// <summary>
/// How the deployable hosting Tracking runs: how many replicas, and whether each is held to a CPU quota of its own. The scalability
/// scenario gives every replica the same quota (preregistration §5.3), so that a second replica adds as much CPU as the first has;
/// otherwise every process shares its tier's CPUs.
/// </summary>
public sealed record TrackingSetup
{
    [JsonConstructor]
    private TrackingSetup(int replicas, double? cpusEach)
    {
        Replicas = replicas;
        CpusEach = cpusEach;
    }

    public int Replicas { get; }

    /// <summary>The CPU quota of each replica, within the application tier's CPUs; none outside the scalability scenario.</summary>
    public double? CpusEach { get; }

    public static TrackingSetup One { get; } = new(1, null);

    /// <summary>Replicas sharing the application tier's CPUs with every other process.</summary>
    public static TrackingSetup InPool(int replicas) => new(replicas, null);

    /// <summary>Replicas held to the same quota each, as the scalability scenario runs them.</summary>
    public static TrackingSetup WithQuota(int replicas, double cpusEach) => new(replicas, cpusEach);
}
