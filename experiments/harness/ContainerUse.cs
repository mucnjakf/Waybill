namespace Waybill.Harness;

/// <summary>One container's CPU and memory in the measured window, from cAdvisor's samples.</summary>
public sealed record ContainerUse
{
    public required string Container { get; init; }

    public required string Service { get; init; }

    /// <summary>CPU time used in the window.</summary>
    public required double CoreSeconds { get; init; }

    /// <summary>Mean working set in the window.</summary>
    public required double MeanMemoryMiB { get; init; }

    /// <summary>The longest stretch of the window without a sample; more than 10 s excludes the trial (preregistration §6.4).</summary>
    public required double LongestGapSeconds { get; init; }
}
