namespace Waybill.Analysis;

/// <summary>The trial values one stage brings to the decisions on P and H1.</summary>
public sealed record CampaignSamples
{
    /// <summary>p95 latency at L2.</summary>
    public required IReadOnlyList<double> Latency { get; init; }

    /// <summary>Monthly cost at L2.</summary>
    public required IReadOnlyList<double> Cost { get; init; }

    /// <summary>Maximum sustainable throughput.</summary>
    public required IReadOnlyList<double> Throughput { get; init; }

    /// <summary>Scaling efficiency, one per round.</summary>
    public required IReadOnlyList<double> ScalingEfficiency { get; init; }

    /// <summary>Unaffected success rate in FS3.</summary>
    public required IReadOnlyList<double> FaultIsolation { get; init; }

    public static CampaignSamples Of(IEnumerable<TrialMeasures> ofStage)
    {
        var cells = ofStage.ToLookup(measures => measures.Trial.Cell);
        return new CampaignSamples
        {
            Latency = [.. cells["steady-l2"].Select(one => one.Service.P95)],
            Cost = [.. cells["steady-l2"].Select(one => one.EurPerMonth)],
            Throughput = [.. cells["capacity"].Select(one => one.MaxThroughput!.Value)],
            // The throughput the second replica gained in the same round, per euro it costs.
            ScalingEfficiency =
            [
                .. cells["scalability-1"]
                    .Join(
                        cells["scalability-2"],
                        one => one.Trial.Round,
                        two => two.Trial.Round,
                        (one, two) =>
                            (two.MaxThroughput!.Value - one.MaxThroughput!.Value)
                            / two.AddedReplicaEurPerMonth!.Value
                    ),
            ],
            FaultIsolation = [.. cells["fs3"].Select(one => one.UnaffectedSuccess!.Value)],
        };
    }
}
