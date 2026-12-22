using System.Globalization;

namespace Waybill.Harness;

/// <summary>
/// Runs a campaign's trials in their order (preregistration §6.3), each from a stage started from its seed state, and repeats a trial
/// that the harness failed (§6.4). Everything goes to experiments/harness/results/&lt;campaign&gt;: the order in campaign.json, every
/// attempt in log.jsonl, and each attempt's results in a folder of its own. Run again, it continues after the last trial kept.
/// </summary>
public static class Campaign
{
    /// <summary>A trial excluded this often is not repeated again: the harness or the machine needs a person.</summary>
    private const int MostAttempts = 3;

    public const string PlanFile = "campaign.json";

    public const string LogFile = "log.jsonl";

    /// <summary>The campaign's folder.</summary>
    public static async Task<string> FolderOfAsync(string name) =>
        Path.Combine((await StageFiles.OfAsync(Stage.S0)).Harness, "results", name);

    /// <summary>Runs every trial not kept yet; returns whether all of them are kept.</summary>
    public static async Task<bool> RunAsync(string folder, CampaignPlan plan)
    {
        var log = CampaignLog.Read(Path.Combine(folder, LogFile));
        foreach (var interrupted in log.Interrupted())
        {
            log.Append(
                interrupted.Number,
                interrupted.Attempt,
                CampaignEvent.Excluded,
                ["the campaign was interrupted during the trial"]
            );
        }

        var pending = plan.Trials.Where(trial => !log.IsKept(trial.Number)).ToList();
        Console.WriteLine(
            $"{plan.Trials.Count - pending.Count} of {plan.Trials.Count} trials kept, {pending.Count} to run."
        );
        foreach (var trial in pending)
        {
            if (!await RunTrialAsync(folder, plan, log, trial))
            {
                return false;
            }
        }

        foreach (var stage in Stage.All)
        {
            await StageLifecycle.DownAsync(stage);
        }

        Console.WriteLine($"All {plan.Trials.Count} trials kept, in {folder}.");
        return true;
    }

    /// <summary>Attempts a trial until it is kept; false if it is refused or excluded too often.</summary>
    private static async Task<bool> RunTrialAsync(
        string folder,
        CampaignPlan plan,
        CampaignLog log,
        CampaignTrial trial
    )
    {
        while (log.AttemptsAt(trial.Number) < MostAttempts)
        {
            var attempt = log.AttemptsAt(trial.Number) + 1;
            Console.WriteLine(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Trial {trial.Number} of {plan.Trials.Count}, round {trial.Round}: {trial.Cell} on {trial.Stage} at {trial.Rate} req/s, attempt {attempt}."
                )
            );
            log.Append(trial.Number, attempt, CampaignEvent.Started, []);
            var outcome = await AttemptAsync(
                plan,
                trial,
                Path.Combine(folder, trial.FolderOf(attempt))
            );
            (CampaignEvent Happened, IReadOnlyList<string> Reasons) ended = outcome switch
            {
                TrialKept => (CampaignEvent.Kept, []),
                TrialExcluded excluded => (CampaignEvent.Excluded, excluded.Reasons),
                TrialRefused => (CampaignEvent.Refused, []),
            };
            log.Append(trial.Number, attempt, ended.Happened, ended.Reasons);
            if (ended.Happened == CampaignEvent.Kept)
            {
                return true;
            }

            if (ended.Happened == CampaignEvent.Refused)
            {
                Console.Error.WriteLine($"Trial {trial.Number} cannot run: the campaign stops.");
                return false;
            }
        }

        Console.Error.WriteLine(
            $"Trial {trial.Number} was excluded {MostAttempts} times: the campaign stops until someone has looked at {LogFile}."
        );
        return false;
    }

    /// <summary>
    /// One attempt: start the stage from its seed state, run the load, check the results. A program the harness drives failing (a
    /// container that does not start, k6 stopping the trial, a fault that did not happen) is the harness failing, and excludes it.
    /// </summary>
    private static async Task<TrialOutcome> AttemptAsync(
        CampaignPlan plan,
        CampaignTrial trial,
        string results
    )
    {
        var stage = Stage.Find(trial.Stage)
            ?? throw new InvalidDataException($"{PlanFile} names the unknown stage {trial.Stage}.");
        try
        {
            await StageLifecycle.UpAsync(stage, plan.Budgets, plan.TrackingOf(trial));
        }
        catch (InvalidOperationException failure)
        {
            return new TrialExcluded([$"a container failed to start (§6.4): {failure.Message}"]);
        }

        try
        {
            if (!await LoadRun.RunAsync(stage, plan.Budgets, plan.LoadOf(trial), results))
            {
                return new TrialRefused();
            }
        }
        catch (InvalidOperationException failure)
        {
            return new TrialExcluded([$"the harness failed: {failure.Message}"]);
        }

        var reasons = TrialReport.Print(stage, results);
        return reasons.Count == 0 ? new TrialKept() : new TrialExcluded(reasons);
    }
}
