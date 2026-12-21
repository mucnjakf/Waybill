namespace Waybill.Harness;

/// <summary>What a stage's images were built from, and when.</summary>
public sealed record BuildRecord
{
    public required string Stage { get; init; }

    public required string Tag { get; init; }

    public required string Commit { get; init; }

    public required DateTimeOffset BuiltAt { get; init; }

    public required IReadOnlyList<BuiltImage> Images { get; init; }
}
