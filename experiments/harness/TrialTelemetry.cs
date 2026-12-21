using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace Waybill.Harness;

/// <summary>
/// Collects what a trial recorded besides k6's results (preregistration §6.3, step 5, and §6.5): the raw samples Prometheus holds,
/// the bookings' times from the database, and the traces and logs the collector wrote. Runs while the stage is still up.
/// </summary>
public static class TrialTelemetry
{
    /// <summary>The services export their metrics every 5 s and their traces in batches of up to 5 s; this lets the last ones arrive.</summary>
    private static readonly TimeSpan LastExports = TimeSpan.FromSeconds(12);

    public const string CadvisorFile = "cadvisor.json.gz";
    public const string ServiceMetricsFile = "service-metrics.json.gz";
    public const string BookingsFile = "bookings.csv";
    public const string ContainersFile = "containers.csv";
    public const string TelemetryFolder = "telemetry";

    public static async Task CollectAsync(
        Stage stage,
        StageFiles files,
        string results,
        DateTimeOffset stageStartedAt
    )
    {
        await Task.Delay(LastExports);
        var compose = new Compose(stage, files);
        var now = DateTimeOffset.UtcNow;
        var seconds = (int)Math.Ceiling((now - stageStartedAt).TotalSeconds) + 30;

        // Raw samples, not rates: the analysis computes core-seconds and means over exactly the window it needs.
        await SaveQueryAsync(
            compose,
            $"{{job=\"{Monitoring.Cadvisor}\",name=~\"{stage.Project}-.+|{LoadRun.ContainerOf(stage)}\"}}[{seconds}s]",
            now,
            Path.Combine(results, CadvisorFile)
        );
        await SaveQueryAsync(
            compose,
            $"{{job!=\"{Monitoring.Cadvisor}\",job=~\".+\"}}[{seconds}s]",
            now,
            Path.Combine(results, ServiceMetricsFile)
        );
        await SaveBookingsAsync(stage, files, compose, stageStartedAt, results);
        await SaveContainersAsync(stage, results);

        await compose.StopAsync(Monitoring.Collector);
        var telemetry = Path.Combine(results, TelemetryFolder);
        Directory.CreateDirectory(telemetry);
        await compose.CopyOutAsync(Monitoring.Collector, Monitoring.TelemetryFolder, telemetry);
    }

    private static async Task SaveQueryAsync(
        Compose compose,
        string query,
        DateTimeOffset time,
        string target
    )
    {
        var form = string.Create(
            CultureInfo.InvariantCulture,
            $"query={Uri.EscapeDataString(query)}&time={time.ToUnixTimeMilliseconds() / 1000.0:0.000}"
        );
        var json = await compose.ExecAsync(
            Monitoring.Prometheus,
            ["wget", "-q", "-O", "-", "--post-data", form, "http://localhost:9090/api/v1/query"]
        );
        await using var file = File.Create(target);
        await using var gzip = new GZipStream(file, CompressionLevel.Optimal);
        await gzip.WriteAsync(Encoding.UTF8.GetBytes(json));
    }

    /// <summary>
    /// Every container of the stage with its address on the stage's network, which names the services' metrics, traces and logs
    /// (<see cref="Monitoring"/>), so that they can be matched with cAdvisor's samples of the same container.
    /// </summary>
    private static async Task SaveContainersAsync(Stage stage, string results)
    {
        var names = (
            await Tools.ReadAsync(
                "docker",
                [
                    "ps",
                    "--filter",
                    $"label=com.docker.compose.project={stage.Project}",
                    "--format",
                    "{{.Names}}",
                ]
            )
        ).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        List<string> rows = ["container,service,address"];
        foreach (var name in names.Order(StringComparer.Ordinal))
        {
            var details = await Tools.ReadAsync(
                "docker",
                [
                    "inspect",
                    "--format",
                    "{{index .Config.Labels \"com.docker.compose.service\"}},{{range .NetworkSettings.Networks}}{{.IPAddress}}{{end}}",
                    name,
                ]
            );
            rows.Add($"{name},{details.Trim()}");
        }

        await File.WriteAllLinesAsync(Path.Combine(results, ContainersFile), rows);
    }

    /// <summary>
    /// Every shipment booked since the stage started, with the times that give its completion (preregistration §4: from the O3 request
    /// to the final status). The seed's shipments are left out by their identifiers.
    /// </summary>
    private static async Task SaveBookingsAsync(
        Stage stage,
        StageFiles files,
        Compose compose,
        DateTimeOffset since,
        string results
    )
    {
        var seed = File.ReadLines(Path.Combine(files.Pools, "shipments.csv"))
            .ToHashSet(StringComparer.Ordinal);
        var tables = stage.ShipmentsTables;
        var rows = await compose.QueryAsync(
            tables.Database,
            string.Create(
                CultureInfo.InvariantCulture,
                $"SELECT id, status, created_at, confirmed_at, rejected_at FROM {tables.Table("shipments")} WHERE created_at >= TIMESTAMPTZ '{since.UtcDateTime:yyyy-MM-dd HH:mm:ss}Z' - INTERVAL '1 minute' ORDER BY created_at"
            )
        );
        var booked = rows.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Where(row => !seed.Contains(row.Split(',')[0]));
        await File.WriteAllLinesAsync(
            Path.Combine(results, BookingsFile),
            ["id,status,created_at,confirmed_at,rejected_at", .. booked]
        );
    }
}
