using System.Globalization;
using System.IO.Compression;
using System.Text.Json;

namespace Waybill.Harness;

/// <summary>
/// Prints every container's CPU and memory in the measured window, the system under test's total per 1,000 requests, and whether
/// monitoring had a gap of more than 10 s, which excludes the trial (preregistration §4, §6.4).
/// </summary>
public static class ResourceReport
{
    private const double LongestAllowedGapSeconds = 10;

    /// <summary>Prints the report and returns why the trial is excluded, if monitoring had a gap.</summary>
    public static string? Print(Stage stage, string results)
    {
        var window = MeasuredWindow.From(Path.Combine(results, "requests.csv.gz"));
        using var file = File.OpenRead(Path.Combine(results, TrialTelemetry.CadvisorFile));
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var cadvisor = JsonDocument.Parse(gzip);
        var uses = ResourceUse.Of(cadvisor.RootElement, window);

        Console.WriteLine(
            string.Create(
                CultureInfo.InvariantCulture,
                $"Measured window: {window.Seconds:0} s, {window.Requests} requests."
            )
        );
        Console.WriteLine($"{"Container", -34} {"Tier", -12} {"CPU s", 8} {"MiB", 7} {"Gap s", 6}");
        foreach (var use in uses)
        {
            var tier = stage.TierOf(use.Service)?.ToString() ?? "Load";
            Console.WriteLine(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{use.Container, -34} {tier, -12} {use.CoreSeconds, 8:0.0} {use.MeanMemoryMiB, 7:0} {use.LongestGapSeconds, 6:0.0}"
                )
            );
        }

        var underTest = uses.Where(use =>
                stage.TierOf(use.Service) is Tier.Gateway or Tier.Application or Tier.Data
            )
            .ToList();
        var thousands = window.Requests / 1000.0;
        Console.WriteLine(
            string.Create(
                CultureInfo.InvariantCulture,
                $"System under test: {underTest.Sum(use => use.CoreSeconds) / thousands:0.00} core-s and {underTest.Sum(use => use.MeanMemoryMiB):0} MiB on average, per 1,000 requests {underTest.Sum(use => use.MeanMemoryMiB) / thousands:0.0} MiB."
            )
        );

        var gap = uses.Select(use => use.LongestGapSeconds)
            .DefaultIfEmpty(double.PositiveInfinity)
            .Max();
        var exclusion =
            gap <= LongestAllowedGapSeconds && underTest.Count > 0
                ? null
                : string.Create(
                    CultureInfo.InvariantCulture,
                    $"monitoring had a gap of {gap:0.0} s, more than 10 s (§6.4)"
                );
        Console.WriteLine(
            exclusion is null
                ? string.Create(
                    CultureInfo.InvariantCulture,
                    $"Monitoring complete: longest gap {gap:0.0} s."
                )
                : $"Exclude this trial: {exclusion}."
        );
        return exclusion;
    }
}
