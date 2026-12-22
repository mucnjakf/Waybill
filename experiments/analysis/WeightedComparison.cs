namespace Waybill.Analysis;

/// <summary>Scores the stages on every attribute and ranks them under a weight profile (preregistration §9.4).</summary>
public static class WeightedComparison
{
    /// <summary>Scores from 0 to 1, the best stage having 1: its share of the best value, or for a cost the best value's share of it.</summary>
    /// <param name="values">One value per stage.</param>
    /// <param name="higherIsBetter">False for latency, cost, the maintainability composite and operational complexity.</param>
    public static IReadOnlyDictionary<string, double> Scores(
        IReadOnlyDictionary<string, double> values,
        bool higherIsBetter
    )
    {
        var best = higherIsBetter ? values.Values.Max() : values.Values.Min();
        return values.ToDictionary(
            stage => stage.Key,
            stage =>
                higherIsBetter
                    // Nothing gained, or less than nothing, scores 0.
                    ? best <= 0
                        ? 0
                        : Math.Max(0, stage.Value / best)
                    : best / stage.Value
        );
    }

    /// <summary>The weighted sum of every stage, the best first.</summary>
    public static IReadOnlyList<(string Stage, double Score)> Rank(
        IReadOnlyDictionary<Quality, IReadOnlyDictionary<string, double>> scores,
        WeightProfile profile
    ) =>
        [
            .. scores
                .Values.First()
                .Keys.Select(stage =>
                    (
                        Stage: stage,
                        Score: profile.Weights.Sum(weight =>
                            weight.Value * scores[weight.Key][stage]
                        )
                    )
                )
                .OrderByDescending(one => one.Score)
                .ThenBy(one => one.Stage, StringComparer.Ordinal),
        ];

    /// <summary>In what share of the profile's variations the ranking stays the same.</summary>
    public static double Stability(
        IReadOnlyDictionary<Quality, IReadOnlyDictionary<string, double>> scores,
        WeightProfile profile
    )
    {
        var ranking = Order(profile).ToList();
        return profile.Varied().Average(varied => Order(varied).SequenceEqual(ranking) ? 1.0 : 0.0);

        IEnumerable<string> Order(WeightProfile weights) =>
            Rank(scores, weights).Select(one => one.Stage);
    }
}
