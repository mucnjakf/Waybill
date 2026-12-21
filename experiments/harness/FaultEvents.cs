using System.Globalization;
using System.IO.Compression;

namespace Waybill.Harness;

/// <summary>The times k6 recorded for a fault's events, from the per-request results.</summary>
public static class FaultEvents
{
    /// <summary>The time of every event, by its name: injected, removed or kill-requested.</summary>
    public static IReadOnlyDictionary<string, DateTimeOffset> From(string requestsCsvGz)
    {
        using var file = File.OpenRead(requestsCsvGz);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var reader = new StreamReader(gzip);
        Dictionary<string, DateTimeOffset> events = [];
        while (reader.ReadLine() is { } line)
        {
            if (!line.StartsWith("waybill_fault,", StringComparison.Ordinal))
            {
                continue;
            }

            var columns = line.Split(',');
            var name = columns[^2]
                .Split('&')
                .Select(tag => tag.Split('=', 2))
                .Where(tag => tag[0] == "event")
                .Select(tag => tag[1])
                .Single();
            events[name] = DateTimeOffset.FromUnixTimeMilliseconds(
                long.Parse(columns[1], CultureInfo.InvariantCulture)
            );
        }

        return events;
    }
}
