using System.Globalization;
using System.IO.Compression;
using System.Text.Json;

namespace Waybill.Harness;

/// <summary>
/// Prints each operation's failures in the measured window before, during and after the fault, to see at once that the fault happened
/// and what it reached. The analysis computes the registered metrics (§4: unaffected success rate, recovery time) from the results.
/// </summary>
public static class FaultReport
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static void Print(string results)
    {
        var file = Path.Combine(results, "faults.json");
        if (!File.Exists(file))
        {
            return;
        }

        var fault = JsonSerializer.Deserialize<FaultRecord>(File.ReadAllText(file), Json)
            ?? throw new InvalidDataException($"{file} is empty.");
        var (from, to) =
            fault.Fault == Fault.Fs3.ToString()
                ? (fault.ExitedAt, fault.HealthyAt)
                : (fault.InjectedAt, fault.RemovedAt);
        if (from is null || to is null)
        {
            Console.WriteLine($"{fault.Fault}: the fault has no end, so no comparison.");
            return;
        }

        Console.WriteLine(
            string.Create(
                CultureInfo.InvariantCulture,
                $"{fault.Fault} from {from:HH:mm:ss.fff} to {to:HH:mm:ss.fff} ({(to.Value - from.Value).TotalSeconds:0.0} s). Failed requests:"
            )
        );
        Console.WriteLine($"{"Operation", -10} {"Before", 14} {"During", 14} {"After", 14}");
        var counts = Count(Path.Combine(results, "requests.csv.gz"), from.Value, to.Value);
        foreach (var operation in counts.Keys.Order(StringComparer.Ordinal))
        {
            var row = counts[operation];
            Console.WriteLine(
                $"{operation, -10} {Share(row[0]), 14} {Share(row[1]), 14} {Share(row[2]), 14}"
            );
        }

        // O3 answers before the booking is decided, so a refused payment shows only in the booking's status.
        var bookings = Bookings(
            Path.Combine(results, TrialTelemetry.BookingsFile),
            from.Value,
            to.Value
        );
        Console.WriteLine(
            $"{"Rejected", -10} {Share(bookings[0]), 14} {Share(bookings[1]), 14} {Share(bookings[2]), 14}  bookings, by when they were made"
        );
    }

    private static (long Failed, long All)[] Bookings(
        string bookingsCsv,
        DateTimeOffset from,
        DateTimeOffset to
    )
    {
        var counts = new (long Failed, long All)[3];
        foreach (var row in File.ReadLines(bookingsCsv).Skip(1).Select(line => line.Split(',')))
        {
            var created = DateTimeOffset.Parse(row[2], CultureInfo.InvariantCulture);
            var period =
                created < from ? 0
                : created <= to ? 1
                : 2;
            counts[period] = (
                counts[period].Failed + (row[1] == "Rejected" ? 1 : 0),
                counts[period].All + 1
            );
        }

        return counts;
    }

    private static Dictionary<string, (long Failed, long All)[]> Count(
        string requestsCsvGz,
        DateTimeOffset from,
        DateTimeOffset to
    )
    {
        using var stream = File.OpenRead(requestsCsvGz);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var reader = new StreamReader(gzip);
        Dictionary<string, (long Failed, long All)[]> counts = [];
        var start = from.ToUnixTimeMilliseconds();
        var end = to.ToUnixTimeMilliseconds();
        while (reader.ReadLine() is { } line)
        {
            if (
                !line.StartsWith("http_reqs,", StringComparison.Ordinal)
                || !line.Contains("measured=true", StringComparison.Ordinal)
            )
            {
                continue;
            }

            var columns = line.Split(',');
            var time = long.Parse(columns[1], CultureInfo.InvariantCulture);
            var period =
                time < start ? 0
                : time <= end ? 1
                : 2;
            var row = counts.TryGetValue(columns[6], out var found)
                ? found
                : counts[columns[6]] = new (long, long)[3];
            row[period] = (
                row[period].Failed + (columns[4] == "false" ? 1 : 0),
                row[period].All + 1
            );
        }

        return counts;
    }

    private static string Share((long Failed, long All) count) =>
        count.All == 0
            ? "-"
            : string.Create(
                CultureInfo.InvariantCulture,
                $"{100.0 * count.Failed / count.All:0.0} % of {count.All}"
            );
}
