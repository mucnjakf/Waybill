using System.Globalization;
using Waybill.Harness;

namespace Waybill.Analysis;

/// <summary>The weighted comparison of the stages (preregistration §9.4), from the campaign, the static metrics and the build times.</summary>
public static class StageComparison
{
    /// <summary>The scores of every stage per attribute, from medians over the trials.</summary>
    public static IReadOnlyDictionary<Quality, IReadOnlyDictionary<string, double>> Scores(
        IReadOnlyDictionary<string, CampaignSamples> samples,
        IReadOnlyDictionary<string, double> maintainability,
        IReadOnlyDictionary<string, OperationalComplexity> operations
    )
    {
        return new Dictionary<Quality, IReadOnlyDictionary<string, double>>
        {
            [Quality.Performance] = Of(one => one.Latency, higherIsBetter: false),
            [Quality.Cost] = Of(one => one.Cost, higherIsBetter: false),
            [Quality.Scalability] = Of(one => one.ScalingEfficiency, higherIsBetter: true),
            [Quality.Resilience] = Of(one => one.FaultIsolation, higherIsBetter: true),
            [Quality.Maintainability] = WeightedComparison.Scores(
                maintainability,
                higherIsBetter: false
            ),
            [Quality.OperationalComplexity] = WeightedComparison.Scores(
                operations.ToDictionary(
                    stage => stage.Key,
                    stage => stage.Value.CompositeAgainst(operations[Stage.S0.Id])
                ),
                higherIsBetter: false
            ),
        };

        IReadOnlyDictionary<string, double> Of(
            Func<CampaignSamples, IReadOnlyList<double>> values,
            bool higherIsBetter
        ) =>
            WeightedComparison.Scores(
                samples.ToDictionary(
                    stage => stage.Key,
                    stage => Median.Of([.. values(stage.Value)])
                ),
                higherIsBetter
            );
    }

    /// <summary>C of every stage, as registered, from the file the command static wrote.</summary>
    public static IReadOnlyDictionary<string, double> ReadMaintainability(string file) =>
        File.ReadLines(file)
            .Select(row => row.Split(','))
            .Where(row => row[0] == "registered")
            .ToDictionary(
                row => row[1].ToLowerInvariant(),
                row => double.Parse(row[^1], CultureInfo.InvariantCulture)
            );

    /// <summary>The median build time of every stage, from the file the harness wrote.</summary>
    public static IReadOnlyDictionary<string, double> ReadBuildTimes(string file) =>
        File.ReadLines(file)
            .Skip(1)
            .Select(row => row.Split(','))
            .GroupBy(row => row[1], row => double.Parse(row[2], CultureInfo.InvariantCulture))
            .ToDictionary(stage => stage.Key, stage => Median.Of([.. stage]));

    public static IEnumerable<string> OperationsTable(
        IReadOnlyDictionary<string, OperationalComplexity> operations
    ) =>
        [
            "stage,deployables,infrastructure,descriptor_lines,build_s,start_s,composite",
            .. operations.Select(stage =>
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{stage.Key},{stage.Value.Deployables},{stage.Value.Infrastructure},{stage.Value.DescriptorLines},{stage.Value.BuildSeconds:0.0},{stage.Value.StartSeconds:0.0},{stage.Value.CompositeAgainst(operations[Stage.S0.Id]):0.000}"
                )
            ),
        ];

    public static IEnumerable<string> ScoresTable(
        IReadOnlyDictionary<Quality, IReadOnlyDictionary<string, double>> scores
    ) =>
        [
            "attribute,s0,s1,s2",
            .. scores.Select(attribute =>
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{attribute.Key},{attribute.Value["s0"]:0.000},{attribute.Value["s1"]:0.000},{attribute.Value["s2"]:0.000}"
                )
            ),
        ];

    public static IEnumerable<string> RankingTable(
        IReadOnlyDictionary<Quality, IReadOnlyDictionary<string, double>> scores
    ) =>
        [
            "profile,rank,stage,score,ranking_stable_in",
            .. WeightProfile.Registered.SelectMany(profile =>
                WeightedComparison
                    .Rank(scores, profile)
                    .Select(
                        (one, index) =>
                            string.Create(
                                CultureInfo.InvariantCulture,
                                $"\"{profile.Name}\",{index + 1},{one.Stage},{one.Score:0.000},{WeightedComparison.Stability(scores, profile):0.00}"
                            )
                    )
            ),
        ];
}
