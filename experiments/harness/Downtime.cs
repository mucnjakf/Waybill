using System.Globalization;

namespace Waybill.Harness;

/// <summary>
/// The downtime of a cut-over: the total duration of failed probe requests (preregistration §7.4). The probes are sent at a constant
/// rate, so each stands for the time until the next one, 50 ms at 20 req/s, and the downtime is their number times that. The time a
/// failed request itself took would not measure it: a refused connection fails within a millisecond.
/// </summary>
public sealed record Downtime
{
    public required double Seconds { get; init; }

    public required int FailedProbes { get; init; }

    public required int Probes { get; init; }

    /// <summary>From the first failed probe to the last, with whatever succeeded in between.</summary>
    public required double SpanSeconds { get; init; }

    public required DateTimeOffset? FirstFailed { get; init; }

    public required DateTimeOffset? LastFailed { get; init; }

    /// <summary>The failed probes by their answer: a status, "none" without an answer, "slow" for a success after more than 1 s.</summary>
    public required IReadOnlyDictionary<string, int> Failures { get; init; }

    /// <summary>What excludes the replay: failures before the cut-over or at the very end, or probes that were not sent.</summary>
    public required IReadOnlyList<string> Problems { get; init; }

    public static Downtime Of(
        IReadOnlyList<Probe> probes,
        long dropped,
        DateTimeOffset scriptStarted
    )
    {
        List<string> problems = [];
        if (dropped > 0)
        {
            problems.Add($"k6 did not send {dropped} probes");
        }

        if (probes.Count == 0)
        {
            throw new InvalidOperationException("k6 recorded no probes.");
        }

        var judgedFrom = probes[0].Started.AddSeconds(CutOverTimes.WarmupSeconds);
        var before = probes
            .Where(probe => probe.Started >= judgedFrom && probe.Started < scriptStarted)
            .ToList();
        var failedBefore = before.Count(probe => probe.Failed);
        if (before.Count == 0 || failedBefore > 0)
        {
            problems.Add(
                $"{failedBefore} of {before.Count} probes failed before the cut-over started"
            );
        }

        var during = probes.Where(probe => probe.Started >= scriptStarted).ToList();
        var failed = during.Where(probe => probe.Failed).ToList();
        var recoveredFrom = probes[^1].Started.AddSeconds(-CutOverTimes.RecoveredSeconds);
        var failedAfter = failed.Count(probe => probe.Started >= recoveredFrom);
        if (failedAfter > 0)
        {
            problems.Add(
                $"{failedAfter} probes still failed in the last {CutOverTimes.RecoveredSeconds} s"
            );
        }

        const double Interval = 1.0 / CutOverTimes.ProbesPerSecond;
        return new Downtime
        {
            Seconds = Math.Round(failed.Count * Interval, 2),
            FailedProbes = failed.Count,
            Probes = during.Count,
            SpanSeconds =
                failed.Count == 0
                    ? 0
                    : Math.Round(
                        (failed[^1].Started - failed[0].Started).TotalSeconds + Interval,
                        2
                    ),
            FirstFailed = failed.FirstOrDefault()?.Started,
            LastFailed = failed.LastOrDefault()?.Started,
            Failures = failed
                .GroupBy(Kind)
                .OrderBy(kind => kind.Key, StringComparer.Ordinal)
                .ToDictionary(kind => kind.Key, kind => kind.Count()),
            Problems = problems,
        };
    }

    private static string Kind(Probe probe) =>
        probe.Status == 0 ? "none"
        : probe.Status is >= 200 and <= 299 ? "slow"
        : probe.Status.ToString(CultureInfo.InvariantCulture);
}
