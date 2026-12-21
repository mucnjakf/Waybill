namespace Waybill.Harness;

/// <summary>What the seed volume of a stage holds.</summary>
public sealed record SeedRecord
{
    public required string Stage { get; init; }

    public required int Shipments { get; init; }

    /// <summary>The data set is identified by the generator's seed together with its commit (tools/Waybill.DataGenerator/README.md).</summary>
    public required string GeneratorCommit { get; init; }

    public required DateTimeOffset SeededAt { get; init; }

    public required double Seconds { get; init; }
}
