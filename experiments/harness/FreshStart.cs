namespace Waybill.Harness;

/// <summary>
/// Left by <c>up</c> once a stage runs from its seed state, and used up by the trial that runs on it, so that no trial runs on
/// identifiers an earlier one has used (preregistration §6.3, step 1). Taking the stage down removes it.
/// </summary>
public sealed record FreshStart
{
    public required DateTimeOffset StartedAt { get; init; }

    /// <summary>From starting the containers until every one was healthy: the cold-start time (preregistration §4).</summary>
    public double? StartSeconds { get; init; }

    public required TrackingSetup Tracking { get; init; }
}
