using System.Globalization;

namespace Waybill.ExternalSystems.Simulation;

/// <summary>How a simulated provider behaves: a fixed latency per request and a failure rate.</summary>
/// <param name="LatencyMs">Added to every request, in milliseconds.</param>
/// <param name="FailureRate">The share of requests answered with 503, from 0 to 1.</param>
public sealed record ProviderBehaviour(int LatencyMs, decimal FailureRate)
{
    public const int MaxLatencyMs = 60_000;

    public IReadOnlyList<string> Problems()
    {
        List<string> problems = [];
        if (LatencyMs is < 0 or > MaxLatencyMs)
        {
            problems.Add(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"The latency is between 0 and {MaxLatencyMs} ms."
                )
            );
        }

        if (FailureRate is < 0m or > 1m)
        {
            problems.Add("The failure rate is between 0 and 1.");
        }

        return problems;
    }
}
