using System.Globalization;
using System.Text.Json;

namespace Waybill.Harness;

/// <summary>
/// Finds L_max with S0 at a steady rate (preregistration §5.4), each run from the seed state like a trial, an excluded run repeated
/// (§6.4). Everything goes to experiments/harness/results/&lt;name&gt;: settings.json, every kept run in runs.jsonl, every exclusion in
/// exclusions.jsonl, each run's results in a folder of its own, and at the end calibration.json with L_max and the rates derived from
/// it. Run again, it continues the search from runs.jsonl.
/// </summary>
public static class Calibration
{
    private const int MostExclusionsInARow = 3;

    private const string SettingsFile = "settings.json";
    private const string RunsFile = "runs.jsonl";
    private const string ExclusionsFile = "exclusions.jsonl";
    private const string ResultFile = "calibration.json";

    /// <summary>The steady loads as shares of L_max (preregistration §5.3).</summary>
    private static readonly IReadOnlyDictionary<string, double> Loads = new Dictionary<
        string,
        double
    >
    {
        ["L1"] = 0.30,
        ["L2"] = 0.60,
        ["L3"] = 0.85,
    };

    /// <summary>Starts the calibration with these settings, or continues it if the folder holds one already; returns whether L_max was found.</summary>
    public static async Task<bool> RunAsync(string folder, CalibrationSettings given)
    {
        var settingsFile = Path.Combine(folder, SettingsFile);
        CalibrationSettings settings = File.Exists(settingsFile)
            ? JsonSerializer.Deserialize<CalibrationSettings>(
                await File.ReadAllTextAsync(settingsFile),
                CampaignPlan.Json
            )!
            : given;
        if (
            JsonSerializer.Serialize(settings.Budgets, CampaignPlan.Json)
            != JsonSerializer.Serialize(given.Budgets, CampaignPlan.Json)
        )
        {
            Console.Error.WriteLine(
                $"This calibration was started with other budgets; see {settingsFile}."
            );
            return false;
        }

        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(
            settingsFile,
            JsonSerializer.Serialize(settings, CampaignPlan.Json)
        );
        var runs = ReadLines<CalibrationRun>(Path.Combine(folder, RunsFile));
        var exclusionsInARow = 0;
        while (true)
        {
            var next = CalibrationSearch.Next(runs);
            var done = await (
                next switch
                {
                    RunAtStep run => RunStepAsync(run.Step),
                    LMaxFound found => FinishAsync(found.Step),
                    LMaxNotFound => NotFoundAsync(),
                }
            );
            if (done is { } ended)
            {
                return ended;
            }
        }

        async Task<bool?> RunStepAsync(int step)
        {
            var rate = CalibrationSearch.RateOf(settings.Estimate, step);
            var number = Directory.GetDirectories(folder).Length + 1;
            var results = Path.Combine(
                folder,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{number:000}-step{step:+0;-0;0}-{rate}"
                )
            );
            Console.WriteLine(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Calibration run {number}: S0 at {rate} req/s (step {step}), {runs.Count(run => run.Step == step)} of {CalibrationSearch.RunsToPass} so far."
                )
            );
            var plan = LoadPlan.For(LoadScenario.Steady, rate, settings.Times);
            List<string> reasons;
            try
            {
                await StageLifecycle.UpAsync(Stage.S0, settings.Budgets, TrackingSetup.One);
                reasons = await LoadRun.RunAsync(Stage.S0, settings.Budgets, plan, results)
                    ? [.. TrialReport.Print(Stage.S0, results)]
                    : ["the run could not start"];
            }
            catch (InvalidOperationException failure)
            {
                reasons = [$"the harness failed: {failure.Message}"];
            }

            if (reasons.Count > 0)
            {
                AppendLine(
                    Path.Combine(folder, ExclusionsFile),
                    new
                    {
                        Step = step,
                        Rate = rate,
                        Folder = Path.GetFileName(results),
                        Reasons = reasons,
                    }
                );
                exclusionsInARow++;
                if (exclusionsInARow < MostExclusionsInARow)
                {
                    return null;
                }

                Console.Error.WriteLine(
                    $"{MostExclusionsInARow} runs in a row excluded: the calibration stops; see {ExclusionsFile}."
                );
                return false;
            }

            exclusionsInARow = 0;
            var level = ServiceLevel.From(results);
            var record = new CalibrationRun
            {
                Step = step,
                Rate = rate,
                P95Milliseconds = level.P95Milliseconds,
                ErrorRate = level.ErrorRate,
                Meets = level.Meets,
                Folder = Path.GetFileName(results),
            };
            runs.Add(record);
            AppendLine(Path.Combine(folder, RunsFile), record);
            return null;
        }

        async Task<bool?> FinishAsync(int step)
        {
            var lmax = CalibrationSearch.RateOf(settings.Estimate, step);
            var result = new
            {
                settings.Estimate,
                LMax = lmax,
                Loads = Loads.ToDictionary(
                    load => load.Key,
                    load => Math.Round(load.Value * lmax, 2)
                ),
                Ramp = new { From = 0.5 * lmax, To = 2.0 * lmax },
                Runs = runs,
            };
            await File.WriteAllTextAsync(
                Path.Combine(folder, ResultFile),
                JsonSerializer.Serialize(result, CampaignPlan.Json)
            );
            await StageLifecycle.DownAsync(Stage.S0);
            Console.WriteLine(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"L_max is {lmax} req/s: S0 met the SLO {CalibrationSearch.RunsToPass} times in a row there, and not at the step above. See {ResultFile}."
                )
            );
            return true;
        }

        async Task<bool?> NotFoundAsync()
        {
            await StageLifecycle.DownAsync(Stage.S0);
            Console.Error.WriteLine("S0 met the SLO at no rate down to 5 % of the estimate.");
            return false;
        }
    }

    private static List<T> ReadLines<T>(string file) =>
        File.Exists(file)
            ?
            [
                .. File.ReadLines(file)
                    .Where(line => line.Length > 0)
                    .Select(line => JsonSerializer.Deserialize<T>(line, CampaignPlan.Json)!),
            ]
            : [];

    private static void AppendLine(string file, object entry) =>
        File.AppendAllText(file, JsonSerializer.Serialize(entry, CampaignPlan.Line) + "\n");
}
