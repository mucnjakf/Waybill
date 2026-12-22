namespace Waybill.Analysis.Tests;

/// <summary>The decision rules on invented campaigns where the right decision is plain.</summary>
public sealed class CampaignDecisionsTests
{
    private static readonly CampaignSamples Monolith = Samples(100, 100, 100, 10, 0.05);

    [Fact]
    public void Of_ClearDifferencesAsExpected_AllHold()
    {
        var decisions = CampaignDecisions.Of(
            Monolith,
            Samples(103, 103, 98, 10, 0.05),
            Samples(150, 160, 80, 30, 0.99)
        );

        decisions.Should().OnlyContain(one => one.Holds);
        CampaignDecisions.Holds(decisions, "P").Should().BeTrue();
        CampaignDecisions.Holds(decisions, "H1").Should().BeTrue();
    }

    [Fact]
    public void Of_ThreeEqualStages_PFails_AndH1Holds()
    {
        var decisions = CampaignDecisions.Of(Monolith, Monolith, Monolith);

        decisions
            .Where(one => one.Holds)
            .Select(one => one.Part)
            .Should()
            .Equal("H1 (a)", "H1 (b)", "H1 (c)");
    }

    [Theory]
    [InlineData(120, 100, 100, "H1 (a)")]
    [InlineData(100, 120, 100, "H1 (c)")]
    [InlineData(100, 100, 80, "H1 (b)")]
    public void Of_ModularMonolithWorseInOne_OnlyThatPartFails(
        double latency,
        double cost,
        double throughput,
        string failing
    )
    {
        var decisions = CampaignDecisions.Of(
            Monolith,
            Samples(latency, cost, throughput, 10, 0.05),
            Samples(150, 160, 80, 30, 0.99)
        );

        decisions.Where(one => !one.Holds).Select(one => one.Part).Should().Equal(failing);
        CampaignDecisions.Holds(decisions, "H1").Should().BeFalse();
        CampaignDecisions.Holds(decisions, "P").Should().BeTrue();
    }

    /// <summary>As many trials as registered, spread within 2 % of the given medians.</summary>
    private static CampaignSamples Samples(
        double latency,
        double cost,
        double throughput,
        double scaling,
        double isolation
    ) =>
        new()
        {
            Latency = Around(latency, 10),
            Cost = Around(cost, 10),
            Throughput = Around(throughput, 10),
            ScalingEfficiency = Around(scaling, 5),
            FaultIsolation = Around(isolation, 5),
        };

    private static double[] Around(double median, int trials) =>
        [
            .. Enumerable
                .Range(0, trials)
                .Select(trial => median * (0.98 + (0.04 * trial / (trials - 1)))),
        ];
}
