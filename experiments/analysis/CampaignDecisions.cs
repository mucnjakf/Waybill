namespace Waybill.Analysis;

/// <summary>The decision rules that need the campaign: P and H1 (preregistration §9.2).</summary>
public static class CampaignDecisions
{
    /// <summary>Of the bootstrap; fixed before the campaign.</summary>
    private const int Seed = 20261128;

    public static IReadOnlyList<Decision> Of(
        CampaignSamples s0,
        CampaignSamples s1,
        CampaignSamples s2
    )
    {
        var scaling = Superiority.Of(s2.ScalingEfficiency, s0.ScalingEfficiency);
        var isolation = Superiority.Of(s2.FaultIsolation, s0.FaultIsolation);
        var adjusted = Holm.Adjust([scaling.P, isolation.P]);
        return
        [
            Decision.OnRatio(
                "P (a)",
                "p95 latency at L2, S2/S0",
                Ratio(s2.Latency, s0.Latency),
                interval => interval.Lower > 1
            ),
            Decision.OnRatio("P (b)", "cost at L2, S2/S0", Ratio(s2.Cost, s0.Cost), interval =>
                interval.Lower > 1
            ),
            Decision.OnSuperiority("P (c)", "scaling efficiency, S2 > S0", scaling, adjusted[0]),
            Decision.OnSuperiority(
                "P (d)",
                "unaffected success rate in FS3, S2 > S0",
                isolation,
                adjusted[1]
            ),
            Decision.OnRatio(
                "H1 (a)",
                "p95 latency at L2, S1/S0",
                Ratio(s1.Latency, s0.Latency),
                interval => interval.Upper <= 1.10
            ),
            Decision.OnRatio(
                "H1 (b)",
                "maximum sustainable throughput, S1/S0",
                Ratio(s1.Throughput, s0.Throughput),
                interval => interval.Lower >= 0.90
            ),
            Decision.OnRatio("H1 (c)", "cost at L2, S1/S0", Ratio(s1.Cost, s0.Cost), interval =>
                interval.Upper <= 1.10
            ),
        ];
    }

    /// <summary>P or H1 holds if all of its parts do.</summary>
    public static bool Holds(IEnumerable<Decision> decisions, string hypothesis) =>
        decisions
            .Where(one => one.Part.StartsWith(hypothesis + " ", StringComparison.Ordinal))
            .All(one => one.Holds);

    private static RatioInterval Ratio(
        IReadOnlyList<double> numerator,
        IReadOnlyList<double> denominator
    ) => RatioInterval.Bootstrap(numerator, denominator, Seed);
}
