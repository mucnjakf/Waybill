using System.Globalization;
using System.IO.Compression;

namespace Waybill.Harness;

/// <summary>When the measured phases of a trial ran, by k6's own clock, and how many requests they made.</summary>
public sealed record MeasuredWindow(DateTimeOffset Start, DateTimeOffset End, long Requests)
{
    public double Seconds => (End - Start).TotalSeconds;

    /// <summary>From the per-request results: the first and last measured request.</summary>
    public static MeasuredWindow From(string requestsCsvGz)
    {
        using var file = File.OpenRead(requestsCsvGz);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var reader = new StreamReader(gzip);
        long first = long.MaxValue;
        long last = long.MinValue;
        long requests = 0;
        while (reader.ReadLine() is { } line)
        {
            if (
                !line.StartsWith("http_reqs,", StringComparison.Ordinal)
                || !line.Contains("measured=true", StringComparison.Ordinal)
            )
            {
                continue;
            }

            var milliseconds = long.Parse(line.Split(',')[1], CultureInfo.InvariantCulture);
            first = Math.Min(first, milliseconds);
            last = Math.Max(last, milliseconds);
            requests++;
        }

        return requests == 0
            ? throw new InvalidDataException($"{requestsCsvGz} has no measured requests.")
            : new MeasuredWindow(
                DateTimeOffset.FromUnixTimeMilliseconds(first),
                DateTimeOffset.FromUnixTimeMilliseconds(last),
                requests
            );
    }
}
