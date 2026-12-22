using System.Globalization;
using System.IO.Compression;
using System.Text.Json;

namespace Waybill.Harness;

/// <summary>
/// The iterations k6 planned and dropped in a trial, and of the dropped ones those it dropped while every virtual user it may have
/// was busy. k6 may have one user per request in flight at the request timeout, so all of them are busy only when the system under
/// test leaves requests unanswered for seconds; those drops are the system's, and the others the load generator's, which alone
/// exclude a trial (preregistration §6.4, clarified in docs/deviations.md, 21 Dec).
/// </summary>
public sealed record DroppedIterations(
    long Planned,
    long Dropped,
    long AtUserLimit,
    long AtUserLimitWhileMeasured
)
{
    /// <summary>The ones dropped at the user limit in the measured phases, one by one, for the analysis.</summary>
    public required IReadOnlyList<UnservedIterations> Unserved { get; init; }

    /// <summary>More than this share of the planned iterations dropped by the load generator excludes the trial.</summary>
    private const double MostByLoadGenerator = 0.01;

    public long ByLoadGenerator => Dropped - AtUserLimit;

    public bool Excludes => ByLoadGenerator > Planned * MostByLoadGenerator;

    /// <summary>From the trial's plan and per-request results, with k6's count of active users, which it records every second.</summary>
    public static DroppedIterations From(string results)
    {
        using var plan = JsonDocument.Parse(File.ReadAllText(Path.Combine(results, "plan.json")));
        var phases = plan.RootElement.GetProperty("phases").EnumerateArray().ToList();
        var measured = phases
            .Where(phase => phase.GetProperty("measured").GetBoolean())
            .Select(phase => phase.GetProperty("name").GetString()!)
            .ToHashSet();
        var mostUsers = phases.ToDictionary(
            phase => phase.GetProperty("name").GetString()!,
            phase => phase.GetProperty("mostUsers").GetInt64()
        );
        var planned = phases.Sum(phase =>
            (
                (
                    phase.GetProperty("perMinute").GetInt64()
                    * phase.GetProperty("seconds").GetInt64()
                ) + 59
            ) / 60
        );

        SortedDictionary<long, long> activeUsers = [];
        List<(long Milliseconds, string Phase, long Count)> drops = [];
        using var file = File.OpenRead(Path.Combine(results, "requests.csv.gz"));
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var reader = new StreamReader(gzip);
        while (reader.ReadLine() is { } line)
        {
            if (line.StartsWith("vus,", StringComparison.Ordinal))
            {
                var columns = line.Split(',');
                activeUsers[Milliseconds(columns)] = (long)
                    double.Parse(columns[2], CultureInfo.InvariantCulture);
            }
            else if (line.StartsWith("dropped_iterations,", StringComparison.Ordinal))
            {
                var columns = line.Split(',');
                drops.Add(
                    (
                        Milliseconds(columns),
                        columns[7],
                        (long)double.Parse(columns[2], CultureInfo.InvariantCulture)
                    )
                );
            }
        }

        var samples = activeUsers.ToList();
        var atLimit = drops
            .Where(drop => BusiestAround(samples, drop.Milliseconds) >= mostUsers[drop.Phase])
            .ToList();
        return new DroppedIterations(
            planned,
            drops.Sum(drop => drop.Count),
            atLimit.Sum(drop => drop.Count),
            atLimit.Where(drop => measured.Contains(drop.Phase)).Sum(drop => drop.Count)
        )
        {
            Unserved =
            [
                .. atLimit
                    .Where(drop => measured.Contains(drop.Phase))
                    .Select(drop => new UnservedIterations(
                        drop.Milliseconds,
                        drop.Phase,
                        drop.Count
                    )),
            ],
        };
    }

    /// <summary>The most active users in the samples just before and just after a moment: k6 counts them once a second.</summary>
    private static long BusiestAround(List<KeyValuePair<long, long>> samples, long milliseconds)
    {
        var after = samples.FindIndex(sample => sample.Key >= milliseconds);
        var index = after < 0 ? samples.Count : after;
        return samples
            .Skip(Math.Max(0, index - 1))
            .Take(2)
            .Select(sample => sample.Value)
            .DefaultIfEmpty(0)
            .Max();
    }

    private static long Milliseconds(string[] columns) =>
        long.Parse(columns[1], CultureInfo.InvariantCulture);
}
