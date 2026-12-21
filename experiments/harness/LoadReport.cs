using System.Globalization;
using System.Text.Json;

namespace Waybill.Harness;

/// <summary>
/// Prints a trial's phases from k6's summary, for the person running it, and whether the load generator dropped more than 1 % of the
/// planned iterations, which excludes the trial (preregistration §6.4). The analysis reads the per-request results instead.
/// </summary>
public static class LoadReport
{
    private const double MostDropped = 0.01;

    /// <summary>Prints the report and returns whether the load generator kept to the plan.</summary>
    public static bool Print(string results)
    {
        using var summary = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(results, "summary.json"))
        );
        using var plan = JsonDocument.Parse(File.ReadAllText(Path.Combine(results, "plan.json")));
        var metrics = summary.RootElement.GetProperty("metrics");
        Console.WriteLine(
            $"{"Phase", -8} {"Rate", 8} {"Requests", 9} {"p95 ms", 8} {"Failed", 7} {"Dropped", 8}"
        );
        long planned = 0;
        long dropped = 0;
        foreach (var phase in plan.RootElement.GetProperty("phases").EnumerateArray())
        {
            var name = phase.GetProperty("name").GetString();
            var perMinute = phase.GetProperty("perMinute").GetInt64();
            var seconds = phase.GetProperty("seconds").GetInt64();
            var phaseDropped = (long)Value(
                metrics,
                $"dropped_iterations{{scenario:{name}}}",
                "count"
            );
            planned += ((perMinute * seconds) + 59) / 60;
            dropped += phaseDropped;
            Console.WriteLine(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{name, -8} {perMinute / 60.0, 8:0.##} {Value(metrics, $"http_reqs{{scenario:{name}}}", "count"), 9:0} {Value(metrics, $"http_req_duration{{scenario:{name}}}", "p(95)"), 8:0.0} {Value(metrics, $"http_req_failed{{scenario:{name}}}", "rate"), 7:0.00%} {phaseDropped, 8}"
                )
            );
        }

        var kept = dropped <= planned * MostDropped;
        Console.WriteLine(
            kept
                ? $"The load generator kept to the plan: {dropped} of {planned} iterations dropped."
                : $"Exclude this trial: the load generator dropped {dropped} of {planned} iterations, more than 1 % (§6.4)."
        );
        Console.WriteLine($"Results in {results}");
        return kept;
    }

    private static double Value(JsonElement metrics, string metric, string value) =>
        metrics.TryGetProperty(metric, out var found)
        && found.GetProperty("values").TryGetProperty(value, out var number)
            ? number.GetDouble()
            : 0;
}
