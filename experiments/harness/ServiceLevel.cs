using System.Globalization;
using System.IO.Compression;

namespace Waybill.Harness;

/// <summary>
/// The SLO over all operations in a trial's measured window, at the client (preregistration §5.4): p95 latency at most 100 ms and an
/// error rate of at most 1 %. Iterations the system left unstarted, with every virtual user waiting for it, count as failed requests
/// (docs/deviations.md, 22 Dec).
/// </summary>
public sealed record ServiceLevel(double P95Milliseconds, double ErrorRate, long Requests)
{
    private const double MostP95Milliseconds = 100;

    private const double MostErrorRate = 0.01;

    public bool Meets => P95Milliseconds <= MostP95Milliseconds && ErrorRate <= MostErrorRate;

    /// <summary>From the per-request results; the p95 by nearest rank.</summary>
    public static ServiceLevel From(string results)
    {
        List<double> durations = [];
        long failed = 0;
        using (var file = File.OpenRead(Path.Combine(results, "requests.csv.gz")))
        using (var gzip = new GZipStream(file, CompressionMode.Decompress))
        using (var reader = new StreamReader(gzip))
        {
            while (reader.ReadLine() is { } line)
            {
                if (!line.Contains("measured=true", StringComparison.Ordinal))
                {
                    continue;
                }

                if (line.StartsWith("http_req_duration,", StringComparison.Ordinal))
                {
                    durations.Add(double.Parse(line.Split(',')[2], CultureInfo.InvariantCulture));
                }
                else if (line.StartsWith("http_req_failed,", StringComparison.Ordinal))
                {
                    failed += line.Split(',')[2].StartsWith('1') ? 1 : 0;
                }
            }
        }

        // An unserved request never got an answer: its latency is unbounded.
        var unstarted = DroppedIterations.From(results).AtUserLimitWhileMeasured;
        durations.AddRange(Enumerable.Repeat(double.PositiveInfinity, (int)unstarted));
        durations.Sort();
        var requests = (long)durations.Count;
        var p95 =
            durations.Count == 0
                ? double.PositiveInfinity
                : durations[(int)Math.Ceiling(0.95 * durations.Count) - 1];
        return new ServiceLevel(
            p95,
            requests == 0 ? 1 : (failed + unstarted) / (double)requests,
            requests
        );
    }
}
