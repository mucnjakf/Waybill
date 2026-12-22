namespace Waybill.Analysis.Tests;

public sealed class WeightedComparisonTests
{
    [Fact]
    public void Registered_Weights_AddUpToOne() =>
        WeightProfile
            .Registered.Concat(WeightProfile.Registered.SelectMany(one => one.Varied()))
            .Should()
            .OnlyContain(one => Math.Abs(one.Weights.Values.Sum() - 1) < 1e-12);

    [Fact]
    public void Scores_LowerIsBetter_AreTheBestValuesShare() =>
        WeightedComparison
            .Scores(Stages(100, 200, 400), higherIsBetter: false)
            .Should()
            .Equal(Stages(1, 0.5, 0.25));

    [Fact]
    public void Scores_HigherIsBetter_NothingGainedScoresZero() =>
        WeightedComparison
            .Scores(Stages(-5, 10, 20), higherIsBetter: true)
            .Should()
            .Equal(Stages(0, 0.5, 1));

    [Fact]
    public void Rank_IsTheWeightedSum_BestFirst()
    {
        // S0 is best at cost and useless otherwise, S2 the reverse, S1 half as good at everything.
        var scores = Scores(cost: Stages(1, 0.5, 0), other: Stages(0, 0.5, 1));

        var ranking = WeightedComparison.Rank(scores, WeightProfile.Registered[0]);

        ranking.Select(one => one.Stage).Should().Equal("s2", "s1", "s0");
        ranking[0].Score.Should().BeApproximately(0.70, 1e-12);
        ranking[1].Score.Should().BeApproximately(0.50, 1e-12);
        ranking[2].Score.Should().BeApproximately(0.30, 1e-12);
    }

    [Fact]
    public void Stability_ClearOrder_IsComplete() =>
        WeightedComparison
            .Stability(Scores(Stages(1, 0.5, 0), Stages(1, 0.5, 0)), WeightProfile.Registered[1])
            .Should()
            .Be(1);

    [Fact]
    public void Stability_CloseRace_CountsTheVariationsThatTurnIt()
    {
        // Under W1, S0 scores 0.30 from cost alone and S1 0.29 from the rest. A lower weight of cost turns them, and so does a
        // higher one of performance, maintainability or operational complexity; the other 8 of the 12 variations do not.
        var scores = Scores(cost: Stages(1, 0, 0), other: Stages(0, 0.29 / 0.70, 0));

        WeightedComparison
            .Stability(scores, WeightProfile.Registered[0])
            .Should()
            .BeApproximately(8 / 12.0, 1e-12);
    }

    private static Dictionary<string, double> Stages(double s0, double s1, double s2) =>
        new()
        {
            ["s0"] = s0,
            ["s1"] = s1,
            ["s2"] = s2,
        };

    private static Dictionary<Quality, IReadOnlyDictionary<string, double>> Scores(
        Dictionary<string, double> cost,
        Dictionary<string, double> other
    ) =>
        Enum.GetValues<Quality>()
            .ToDictionary(
                attribute => attribute,
                IReadOnlyDictionary<string, double> (attribute) =>
                    attribute == Quality.Cost ? cost : other
            );
}
