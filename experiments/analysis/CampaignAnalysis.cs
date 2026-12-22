using Waybill.Harness;

namespace Waybill.Analysis;

/// <summary>Turns a campaign's kept trials into the registered measures and the decisions on P and H1.</summary>
public static class CampaignAnalysis
{
    /// <param name="campaign">The campaign's folder.</param>
    /// <param name="prices">What the cost is computed with.</param>
    /// <param name="folder">Where the tables and figures go.</param>
    /// <param name="maintainability">The file the command static wrote.</param>
    /// <param name="buildTimes">The file the harness wrote; without it there is no weighted comparison.</param>
    public static async Task RunAsync(
        string campaign,
        PriceList prices,
        string folder,
        string maintainability,
        string? buildTimes
    )
    {
        var plan = CampaignPlan.Read(Path.Combine(campaign, Campaign.PlanFile))
            ?? throw new InvalidDataException($"{campaign} holds no campaign.");
        var log = CampaignLog.Read(Path.Combine(campaign, Campaign.LogFile));
        // Only what the log keeps: an excluded attempt leaves its folder behind.
        var kept = log
            .Entries.Where(entry => entry.Event == CampaignEvent.Kept)
            .ToDictionary(entry => entry.Number, entry => entry.Attempt);
        var missing = plan.Trials.Count(trial => !kept.ContainsKey(trial.Number));
        if (missing > 0)
        {
            throw new InvalidDataException($"{missing} of {plan.Trials.Count} trials are missing.");
        }

        var trials = plan
            .Trials.AsParallel()
            .AsOrdered()
            .WithDegreeOfParallelism(4)
            .Select(trial =>
                TrialMeasures.Of(
                    trial,
                    TrialResults.Read(Path.Combine(campaign, trial.FolderOf(kept[trial.Number]))),
                    prices
                )
            )
            .ToList();
        var samples = trials
            .GroupBy(measures => measures.Trial.Stage)
            .ToDictionary(stage => stage.Key, CampaignSamples.Of);
        var decisions = CampaignDecisions.Of(
            samples[Stage.S0.Id],
            samples[Stage.S1.Id],
            samples[Stage.S2.Id]
        );

        Directory.CreateDirectory(folder);
        await File.WriteAllLinesAsync(
            Path.Combine(folder, "trials.csv"),
            [TrialMeasures.Header, .. trials.Select(one => one.ToRow())]
        );
        await File.WriteAllLinesAsync(
            Path.Combine(folder, "decisions.csv"),
            [
                "part,measure,evidence,holds",
                .. decisions.Select(one =>
                    $"{one.Part},\"{one.Measure}\",\"{one.Evidence}\",{(one.Holds ? "yes" : "no")}"
                ),
            ]
        );
        await File.WriteAllLinesAsync(
            Path.Combine(folder, "operations.csv"),
            CampaignTables.Operations(trials)
        );
        await File.WriteAllLinesAsync(
            Path.Combine(folder, "summary.csv"),
            CampaignTables.Summary(trials)
        );
        var note = plan.Times.IsProtocol ? null : "Trial of the tools, not a result";
        Figures.Draw(trials, Path.Combine(folder, "figures"), note);
        if (note is not null)
        {
            Console.WriteLine("Not the registered run protocol: these figures are no results.");
        }

        foreach (var decision in decisions)
        {
            Console.WriteLine(
                $"{decision.Part, -7} {(decision.Holds ? "holds" : "fails")}  {decision.Measure}: {decision.Evidence}"
            );
        }

        foreach (var hypothesis in (string[])["P", "H1"])
        {
            Console.WriteLine(
                $"{hypothesis} {(CampaignDecisions.Holds(decisions, hypothesis) ? "holds" : "does not hold")}."
            );
        }

        if (buildTimes is null)
        {
            Console.WriteLine("No weighted comparison: give the build times with --build-times.");
            return;
        }

        await CompareAsync(trials, samples, maintainability, buildTimes, folder);
    }

    private static async Task CompareAsync(
        IReadOnlyList<TrialMeasures> trials,
        IReadOnlyDictionary<string, CampaignSamples> samples,
        string maintainability,
        string buildTimes,
        string folder
    )
    {
        var builds = StageComparison.ReadBuildTimes(buildTimes);
        Dictionary<string, OperationalComplexity> operations = [];
        foreach (var stage in Stage.All)
        {
            double[] starts =
            [
                .. trials
                    .Where(one => one.Trial.Stage == stage.Id && one.Trial.Replicas == 1)
                    .Select(one => one.StageStartSeconds)
                    .OfType<double>(),
            ];
            if (starts.Length == 0)
            {
                throw new InvalidDataException(
                    $"No trial of {stage.Id} recorded how long the stage took to start."
                );
            }

            operations[stage.Id] = await OperationalComplexity.OfAsync(
                stage,
                builds[stage.Id],
                Median.Of(starts)
            );
        }

        var scores = StageComparison.Scores(
            samples,
            StageComparison.ReadMaintainability(maintainability),
            operations
        );
        await WriteAsync("operational-complexity.csv", StageComparison.OperationsTable(operations));
        await WriteAsync("scores.csv", StageComparison.ScoresTable(scores));
        await WriteAsync("ranking.csv", StageComparison.RankingTable(scores));

        async Task WriteAsync(string name, IEnumerable<string> rows)
        {
            string[] all = [.. rows];
            await File.WriteAllLinesAsync(Path.Combine(folder, name), all);
            Console.WriteLine(string.Join(Environment.NewLine, all));
        }
    }
}
