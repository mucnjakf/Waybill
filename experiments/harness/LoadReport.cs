using System.Globalization;
using System.Text.Json;

namespace Waybill.Harness;

/// <summary>
/// Prints a trial's phases from k6's summary, for the person running it, and whether the load generator dropped more than 1 % of the
/// planned iterations, which excludes the trial (preregistration §6.4, see <see cref="DroppedIterations"/>). The analysis reads the
/// per-request results instead.
/// </summary>
public static class LoadReport
{
    /// <summary>Prints the report and returns why the trial is excluded, if the load generator did not keep to the plan.</summary>
    public static string? Print(string results)
    {
        using var summary = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(results, "summary.json"))
        );
        using var plan = JsonDocument.Parse(File.ReadAllText(Path.Combine(results, "plan.json")));
        var metrics = summary.RootElement.GetProperty("metrics");
        Console.WriteLine(
            $"{"Phase", -8} {"Rate", 8} {"Requests", 9} {"p95 ms", 8} {"Failed", 7} {"Dropped", 8}"
        );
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
            Console.WriteLine(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{name, -8} {perMinute / 60.0, 8:0.##} {Value(metrics, $"http_reqs{{scenario:{name}}}", "count"), 9:0} {Value(metrics, $"http_req_duration{{scenario:{name}}}", "p(95)"), 8:0.0} {Value(metrics, $"http_req_failed{{scenario:{name}}}", "rate"), 7:0.00%} {phaseDropped, 8}"
                )
            );
        }

        var dropped = DroppedIterations.From(results);
        var exclusion = dropped.Excludes
            ? $"the load generator dropped {dropped.ByLoadGenerator} of {dropped.Planned} iterations, more than 1 % (§6.4)"
            : null;
        Console.WriteLine(
            exclusion is null
                ? $"The load generator kept to the plan: {dropped.ByLoadGenerator} of {dropped.Planned} iterations dropped."
                : $"Exclude this trial: {exclusion}."
        );
        if (dropped.AtUserLimit > 0)
        {
            Console.WriteLine(
                $"The system left {dropped.AtUserLimit} more iterations unstarted: every virtual user was waiting for an answer."
            );
        }

        Console.WriteLine($"Results in {results}");
        return exclusion;
    }

    private static double Value(JsonElement metrics, string metric, string value) =>
        metrics.TryGetProperty(metric, out var found)
        && found.GetProperty("values").TryGetProperty(value, out var number)
            ? number.GetDouble()
            : 0;
}
