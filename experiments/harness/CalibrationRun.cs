namespace Waybill.Harness;

/// <summary>One kept run of the calibration, as calibration.jsonl records it.</summary>
public sealed record CalibrationRun
{
    /// <summary>The step of the search: the rate is the estimate times 1 + 0.05 × step.</summary>
    public required int Step { get; init; }

    public required double Rate { get; init; }

    public required double P95Milliseconds { get; init; }

    public required double ErrorRate { get; init; }

    public required bool Meets { get; init; }

    public required string Folder { get; init; }
}
