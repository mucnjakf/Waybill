namespace Waybill.Analysis;

/// <summary>How well a set of requests was served: latency percentiles by nearest rank and the share that failed.</summary>
/// <remarks>Requests the system left unstarted count as failed, with an unbounded latency (docs/deviations.md, 22 Dec 2026).</remarks>
public sealed record Service(double P50, double P95, double P99, double ErrorRate)
{
    /// <summary>The SLO (preregistration §5.4).</summary>
    public bool MeetsSlo => P95 <= 100 && ErrorRate <= 0.01;

    public static Service Of(IEnumerable<TrialRequest> requests, long unserved)
    {
        List<double> latencies = [];
        var failed = unserved;
        foreach (var request in requests)
        {
            latencies.Add(request.Milliseconds);
            failed += request.Succeeded ? 0 : 1;
        }

        latencies.Sort();
        var all = latencies.Count + unserved;
        return new Service(Rank(0.50), Rank(0.95), Rank(0.99), all == 0 ? 1 : failed / (double)all);

        double Rank(double share)
        {
            var rank = (long)Math.Ceiling(share * all) - 1;
            return rank >= 0 && rank < latencies.Count
                ? latencies[(int)rank]
                : double.PositiveInfinity;
        }
    }
}
