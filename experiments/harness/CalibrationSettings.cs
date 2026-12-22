namespace Waybill.Harness;

/// <summary>What a calibration was started with, kept in its folder; it is continued only with the same budgets.</summary>
public sealed record CalibrationSettings
{
    /// <summary>The first estimate of L_max, from which the search steps by 5 %.</summary>
    public required double Estimate { get; init; }

    public required LoadTimes Times { get; init; }

    public required Budgets Budgets { get; init; }
}
