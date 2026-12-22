namespace Waybill.Analysis;

/// <summary>One booking made during a trial, with its times from the database.</summary>
/// <param name="Status">Confirmed, Rejected, Pending or Cancelled, at the end of the trial.</param>
/// <param name="CreatedAt">When the shipment was created.</param>
/// <param name="FinishedAt">When it was confirmed or rejected; nothing if it was still pending when the trial ended.</param>
public sealed record TrialBooking(
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? FinishedAt
)
{
    /// <summary>From the request to the final status (preregistration §4); unbounded for a booking without one.</summary>
    public double CompletionMilliseconds =>
        FinishedAt is { } finished
            ? (finished - CreatedAt).TotalMilliseconds
            : double.PositiveInfinity;
}
