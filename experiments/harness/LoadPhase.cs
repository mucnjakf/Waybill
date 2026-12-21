namespace Waybill.Harness;

/// <summary>
/// One phase of a trial at a constant arrival rate. <see cref="Offset"/> is the position of its first request in the sequence of the
/// mix: the positions of the phases before it, so that no two requests share a position even if some are dropped.
/// </summary>
public sealed record LoadPhase
{
    public required string Name { get; init; }

    /// <summary>Requests per minute, so that rates below 1 req/s, and fractions of one, stay exact enough.</summary>
    public required int PerMinute { get; init; }

    public required int StartSeconds { get; init; }

    public required int Seconds { get; init; }

    /// <summary>False for the warm-up, which is discarded (preregistration §6.3).</summary>
    public required bool Measured { get; init; }

    public required long Offset { get; init; }

    public long Planned => ((long)PerMinute * Seconds + 59) / 60;

    /// <summary>
    /// The positions the phase may use: k6 starts one iteration more than the rate times the duration when the last one falls on the
    /// boundary (seen on the laptop, 21 Dec: two requests shared a position and the second was refused).
    /// </summary>
    public long Positions => Planned + 1;

    public double PerSecond => PerMinute / 60.0;
}
