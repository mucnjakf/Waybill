using System.Globalization;
using System.IO.Compression;

namespace Waybill.Harness;

/// <summary>One probe request of a cut-over: when it was sent, by k6's clock, how long the client waited, and the status, 0 for none.</summary>
public sealed record Probe(
    DateTimeOffset Started,
    double Milliseconds,
    string Operation,
    int Status
)
{
    /// <summary>A response slower than this counts as failed (preregistration §7.4).</summary>
    public const double SlowestMilliseconds = 1000;

    /// <summary>An error or a response slower than 1 s.</summary>
    public bool Failed => Status is < 200 or > 299 || Milliseconds > SlowestMilliseconds;

    /// <summary>Every probe in the order it was sent, and how many k6 did not send.</summary>
    public static (IReadOnlyList<Probe> Probes, long Dropped) Read(string csvGz)
    {
        using var file = File.OpenRead(csvGz);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var reader = new StreamReader(gzip);
        List<Probe> probes = [];
        var dropped = 0.0;
        while (reader.ReadLine() is { } line)
        {
            var columns = line.Split(',');
            if (columns[0] == "dropped_iterations")
            {
                dropped += Number(columns[2]);
            }
            else if (columns[0] == "waybill_probe")
            {
                var tags = columns[^2]
                    .Split('&')
                    .Select(tag => tag.Split('=', 2))
                    .ToDictionary(tag => tag[0], tag => tag[1]);
                probes.Add(
                    new Probe(
                        DateTimeOffset.FromUnixTimeMilliseconds(
                            long.Parse(tags["started"], CultureInfo.InvariantCulture)
                        ),
                        Number(columns[2]),
                        tags["operation"],
                        int.Parse(tags["answer"], CultureInfo.InvariantCulture)
                    )
                );
            }
        }

        return ([.. probes.OrderBy(probe => probe.Started)], (long)dropped);
    }

    private static double Number(string value) => double.Parse(value, CultureInfo.InvariantCulture);
}
