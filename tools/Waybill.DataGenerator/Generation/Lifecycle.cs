namespace Waybill.DataGenerator.Generation;

/// <summary>When the steps of one shipment's life happened, up to the end of the history.</summary>
public sealed record Lifecycle(
    Stage Stage,
    DateTimeOffset BookedAt,
    DateTimeOffset? CancelledAt,
    DateTimeOffset? PickedUpAt,
    IReadOnlyList<PlannedAttempt> Attempts
);
