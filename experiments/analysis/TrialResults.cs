using System.Globalization;
using System.IO.Compression;
using System.Text.Json;
using Waybill.Harness;

namespace Waybill.Analysis;

/// <summary>What one kept attempt at a trial recorded, read from its folder.</summary>
public sealed record TrialResults
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public required IReadOnlyList<TrialRequest> Requests { get; init; }

    /// <summary>Requests the system left no room to start; they count as not served.</summary>
    public required IReadOnlyList<UnservedIterations> Unserved { get; init; }

    /// <summary>The bookings made in the measured window.</summary>
    public required IReadOnlyList<TrialBooking> Bookings { get; init; }

    /// <summary>Every container's use of CPU and memory in the measured window.</summary>
    public required IReadOnlyList<ContainerUse> Containers { get; init; }

    public required MeasuredWindow Window { get; init; }

    /// <summary>The arrival rate of every measured phase, in requests per second.</summary>
    public required IReadOnlyDictionary<string, double> Rates { get; init; }

    public FaultRecord? Fault { get; init; }

    /// <summary>How long the stage took to start before the trial; nothing in trials recorded before 22 Dec 2026.</summary>
    public double? StageStartSeconds { get; init; }

    public static TrialResults Read(string folder)
    {
        var requestsFile = Path.Combine(folder, "requests.csv.gz");
        var window = MeasuredWindow.From(requestsFile);
        using var cadvisorFile = File.OpenRead(Path.Combine(folder, TrialTelemetry.CadvisorFile));
        using var cadvisorGzip = new GZipStream(cadvisorFile, CompressionMode.Decompress);
        using var cadvisor = JsonDocument.Parse(cadvisorGzip);
        using var plan = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "plan.json")));
        using var trial = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "trial.json")));
        var faultFile = Path.Combine(folder, "faults.json");
        return new TrialResults
        {
            Requests = ReadRequests(requestsFile),
            Unserved = DroppedIterations.From(folder).Unserved,
            Bookings =
            [
                .. File.ReadLines(Path.Combine(folder, TrialTelemetry.BookingsFile))
                    .Skip(1)
                    .Select(ReadBooking)
                    .Where(booking =>
                        booking.CreatedAt >= window.Start && booking.CreatedAt <= window.End
                    ),
            ],
            Containers = ResourceUse.Of(cadvisor.RootElement, window),
            Window = window,
            Rates = plan
                .RootElement.GetProperty("phases")
                .EnumerateArray()
                .Where(phase => phase.GetProperty("measured").GetBoolean())
                .ToDictionary(
                    phase => phase.GetProperty("name").GetString()!,
                    phase => phase.GetProperty("perMinute").GetInt64() / 60.0
                ),
            Fault = File.Exists(faultFile)
                ? JsonSerializer.Deserialize<FaultRecord>(File.ReadAllText(faultFile), Json)
                : null,
            StageStartSeconds =
                trial.RootElement.TryGetProperty("stageStartSeconds", out var seconds)
                && seconds.ValueKind == JsonValueKind.Number
                    ? seconds.GetDouble()
                    : null,
        };
    }

    private static List<TrialRequest> ReadRequests(string requestsCsvGz)
    {
        using var file = File.OpenRead(requestsCsvGz);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var reader = new StreamReader(gzip);
        List<TrialRequest> requests = [];
        while (reader.ReadLine() is { } line)
        {
            if (
                !line.StartsWith("http_req_duration,", StringComparison.Ordinal)
                || !line.Contains("measured=true", StringComparison.Ordinal)
            )
            {
                continue;
            }

            var columns = line.Split(',');
            requests.Add(
                new TrialRequest(
                    long.Parse(columns[1], CultureInfo.InvariantCulture),
                    double.Parse(columns[2], CultureInfo.InvariantCulture),
                    columns[6],
                    columns[7],
                    columns[4] == "true"
                )
            );
        }

        return requests;
    }

    private static TrialBooking ReadBooking(string row)
    {
        var columns = row.Split(',');
        var finished = columns[3].Length > 0 ? columns[3] : columns[4];
        return new TrialBooking(
            columns[1],
            DateTimeOffset.Parse(columns[2], CultureInfo.InvariantCulture),
            finished.Length > 0 && columns[1] != "Pending"
                ? DateTimeOffset.Parse(finished, CultureInfo.InvariantCulture)
                : null
        );
    }
}
