namespace Waybill.Harness;

/// <summary>What was exported for a stage: the size and SHA-256 of every pool, and how much room the bookable slots have.</summary>
public sealed record PoolRecord
{
    public required string Stage { get; init; }

    public required IReadOnlyDictionary<string, int> Rows { get; init; }

    public required IReadOnlyDictionary<string, string> Sha256 { get; init; }

    /// <summary>The fewest bookable slots any area has: bookings are spread over an area's slots in turn.</summary>
    public required int FewestSlotsInAnArea { get; init; }

    /// <summary>The fewest free places in any bookable slot.</summary>
    public required int FewestFreePlaces { get; init; }

    public required DateTimeOffset ExportedAt { get; init; }
}
