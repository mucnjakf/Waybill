namespace Waybill.Analysis.Tests;

/// <summary>The statistics on examples whose answers can be worked out by hand.</summary>
public sealed class StatisticsTests
{
    [Fact]
    public void Median_EvenCount_IsMeanOfTheMiddleTwo() => Median.Of([4, 1, 10, 2]).Should().Be(3);

    [Fact]
    public void Median_WithUnboundedValues_IsStillANumber()
    {
        const double Never = double.PositiveInfinity;

        Median.Of([1, 2, Never]).Should().Be(2);
        Median.Of([1, Never, Never]).Should().Be(Never);
        Median.Of([Never, Never]).Should().Be(Never);
    }

    [Fact]
    public void Percentile_BetweenTwoValues_IsInterpolated() =>
        Median.Percentile([10, 20, 30], 0.25).Should().Be(15);

    [Fact]
    public void Superiority_FiveTrialsAllGreater_IsOneOfAllDivisions()
    {
        var result = Superiority.Of([6, 7, 8, 9, 10], [1, 2, 3, 4, 5]);

        result.P.Should().BeApproximately(1 / 252.0, 1e-12); // 10 choose 5
        result.A12.Should().Be(1);
    }

    [Fact]
    public void Superiority_AllSmaller_IsNoEvidence() =>
        Superiority.Of([1, 2, 3], [4, 5, 6]).Should().Be(new Superiority(1, 0));

    [Fact]
    public void Superiority_OneExchanged_CountsBothDivisionsAtLeastAsExtreme()
    {
        // U is 8 of 9; of the 20 divisions only this one and the perfect one reach it.
        var result = Superiority.Of([3, 5, 6], [1, 2, 4]);

        result.P.Should().BeApproximately(2 / 20.0, 1e-12);
        result.A12.Should().BeApproximately(8 / 9.0, 1e-12);
    }

    [Fact]
    public void Superiority_WithTies_CountsThemHalf()
    {
        // Of the 6 divisions of 1, 2, 2, 3, two reach U = 3.5: {2, 3}, with either 2.
        var result = Superiority.Of([2, 3], [1, 2]);

        result.P.Should().BeApproximately(2 / 6.0, 1e-12);
        result.A12.Should().Be(3.5 / 4);
    }

    [Fact]
    public void Superiority_AllEqual_IsNoEvidence() =>
        Superiority.Of([5, 5, 5], [5, 5, 5]).Should().Be(new Superiority(1, 0.5));

    [Fact]
    public void Holm_UnorderedValues_AreAdjustedInTheirOrder() =>
        Holm.Adjust([0.01, 0.04, 0.03, 0.005])
            .Should()
            .BeEquivalentTo([0.03, 0.06, 0.06, 0.02], options =>
                options
                    .WithStrictOrdering()
                    .Using<double>(pair =>
                        pair.Subject.Should().BeApproximately(pair.Expectation, 1e-12)
                    )
                    .WhenTypeIs<double>()
            );

    [Fact]
    public void Bootstrap_NoVariation_IsThePointItself() =>
        RatioInterval
            .Bootstrap([3, 3, 3], [2, 2, 2], 1)
            .Should()
            .Be(new RatioInterval(1.5, 1.5, 1.5));

    [Fact]
    public void Bootstrap_TwoTrials_ReachesBothEnds() =>
        // Each value alone is drawn in a quarter of the resamples, more than the 5 % of a tail.
        RatioInterval.Bootstrap([1, 3], [1, 1], 1).Should().Be(new RatioInterval(2, 1, 3));

    [Fact]
    public void Bootstrap_SameSeed_GivesTheSameInterval()
    {
        double[] s1 = [101, 99, 108, 95, 103];
        double[] s0 = [90, 97, 92, 94, 99];

        RatioInterval.Bootstrap(s1, s0, 7).Should().Be(RatioInterval.Bootstrap(s1, s0, 7));
    }

    [Fact]
    public void Bootstrap_KnownTrueRatio_IsCoveredAboutAsOftenAsClaimed()
    {
        // Two stages whose medians truly differ by 1.2, measured 400 times with ten trials each.
        var random = new Random(20261222);
        const int Studies = 400;
        var covered = Enumerable
            .Range(0, Studies)
            .Count(study =>
            {
                var interval = RatioInterval.Bootstrap(Trials(1.2), Trials(1), study);
                return interval.Lower <= 1.2 && interval.Upper >= 1.2;
            });

        (covered / (double)Studies).Should().BeInRange(0.85, 0.98);

        double[] Trials(double median) =>
            [.. Enumerable.Range(0, 10).Select(_ => median * Math.Exp(0.1 * Normal()))];

        double Normal() =>
            Math.Sqrt(-2 * Math.Log(1 - random.NextDouble()))
            * Math.Cos(2 * Math.PI * random.NextDouble());
    }
}
