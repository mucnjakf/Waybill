using System.Globalization;
using System.Text.Json;

namespace Waybill.Harness;

/// <summary>
/// Replays the cut-overs in their order, into experiments/harness/results/&lt;name&gt;. Each attempt has a folder of its own with the script's
/// output (cut-over.log), the probes (probes.csv.gz) and the record (replay.json). An excluded attempt is repeated; run again, the
/// replays that count are kept and the rest are made.
/// </summary>
public static class CutOverRun
{
    public const string PlanFile = "cut-overs.json";

    public const string RecordFile = "replay.json";

    /// <summary>A replay excluded this often is not repeated again: somebody has to look.</summary>
    private const int MostAttempts = 3;

    public static async Task<bool> RunAsync(string harness, string folder, CutOverPlan plan)
    {
        foreach (var replay in plan.Replays)
        {
            var extraction = Extraction.All.First(one => one.Name == replay.Extraction);
            // An attempt without a record was interrupted, and one with a record that excludes it failed.
            var attempts = Directory.GetDirectories(folder, $"{replay.Number:000}-*");
            if (attempts.Any(attempt => Read(attempt) is { Excluded.Count: 0 }))
            {
                continue;
            }

            var kept = false;
            var failed = attempts.Count(attempt => Read(attempt) is not null);
            for (var attempt = attempts.Length + 1; !kept && failed < MostAttempts; attempt++)
            {
                Console.WriteLine(
                    $"Replay {replay.Number} of {plan.Replays.Count}, round {replay.Round}: {extraction.Name}, {extraction.From} to {extraction.To}, attempt {attempt}."
                );
                var record = await CutOverReplay.RunAsync(
                    harness,
                    Path.Combine(folder, $"{replay.Number:000}-{extraction.Name}-{attempt}"),
                    extraction,
                    replay,
                    attempt,
                    plan.Budgets
                );
                Print(record);
                kept = record.Excluded.Count == 0;
                failed += kept ? 0 : 1;
            }

            if (!kept)
            {
                Console.Error.WriteLine(
                    $"Replay {replay.Number} was excluded {MostAttempts} times: stopping until someone has looked."
                );
                return false;
            }
        }

        Summarise(folder);
        return true;
    }

    private static CutOverRecord? Read(string attempt)
    {
        var file = Path.Combine(attempt, RecordFile);
        return File.Exists(file)
            ? JsonSerializer.Deserialize<CutOverRecord>(File.ReadAllText(file), CampaignPlan.Json)
            : null;
    }

    private static void Print(CutOverRecord record)
    {
        if (record.Downtime is { } downtime)
        {
            Console.WriteLine(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Downtime {downtime.Seconds:0.00} s: {downtime.FailedProbes} of {downtime.Probes} probes failed ({string.Join(", ", downtime.Failures.Select(kind => $"{kind.Key} {kind.Value}"))}), over {downtime.SpanSeconds:0.00} s."
                )
            );
        }

        if (record.Phases is { } phases)
        {
            Console.WriteLine($"The script: {phases}.");
        }

        foreach (var reason in record.Excluded)
        {
            Console.WriteLine($"Exclude this replay: {reason}.");
        }
    }

    private static void Summarise(string folder)
    {
        Console.WriteLine($"{"Extraction", -24} {"Replays", 7}  Downtime s, data migration s");
        foreach (
            var extraction in Directory
                .GetDirectories(folder)
                .Select(Read)
                .OfType<CutOverRecord>()
                .Where(record => record.Excluded.Count == 0)
                .GroupBy(record => record.Extraction.Name)
        )
        {
            Console.WriteLine(
                $"{extraction.Key, -24} {extraction.Count(), 7}  {string.Join("; ", extraction.Select(record => string.Create(CultureInfo.InvariantCulture, $"{record.Downtime?.Seconds:0.00}, {record.Phases?.MigrationSeconds:0.00}")))}"
            );
        }
    }
}
