using System.Globalization;
using System.Text.RegularExpressions;

namespace Waybill.Harness;

/// <summary>
/// What the script did and for how long, from the times of the lines it printed. The data migration (preregistration §7.4) is the move of
/// the data with the check of the number of rows, between the stop of the monolith and the start of the new version.
/// </summary>
public sealed partial record CutOverPhases
{
    /// <summary>The old version still runs: the broker, the new database, for one extraction the new service.</summary>
    public required double PrepareSeconds { get; init; }

    /// <summary>From the stop of the gateway until the monolith had finished its messages and stopped.</summary>
    public required double StopSeconds { get; init; }

    public required double MigrationSeconds { get; init; }

    /// <summary>Until every container of the new version was healthy, the gateway last.</summary>
    public required double StartSeconds { get; init; }

    /// <summary>What the script said about the data: the rows it copied, or that there was nothing to copy.</summary>
    public required IReadOnlyList<string> Data { get; init; }

    public static CutOverPhases From(IReadOnlyList<ScriptLine> output, double ended)
    {
        var down = LastIndex(output, output.Count, line =>
            line.Contains("The public API is down", StringComparison.Ordinal)
        );
        var prepared = LastIndex(output, down, ScriptOwn().IsMatch);
        var firstData = output.ToList().FindIndex(line => AboutData().IsMatch(line.Text));
        var lastData = LastIndex(output, output.Count, AboutData().IsMatch);
        // The last thing before the data is the stop of the monolith, or what the script says after it.
        var stopped = LastIndex(output, firstData, line =>
            ScriptOwn().IsMatch(line) || ContainerStopped().IsMatch(line)
        );
        if (prepared < 0 || stopped < down)
        {
            throw new InvalidOperationException(
                "The cut-over script did not print its steps as expected."
            );
        }

        var gatewayStops = output[prepared].At;
        var monolithStopped = output[stopped].At;
        return new CutOverPhases
        {
            PrepareSeconds = Round(gatewayStops),
            StopSeconds = Round(monolithStopped - gatewayStops),
            MigrationSeconds = Round(output[lastData].At - monolithStopped),
            StartSeconds = Round(ended - output[lastData].At),
            Data = [.. output.Select(line => line.Text).Where(line => AboutData().IsMatch(line))],
        };
    }

    public override string ToString() =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"prepared in {PrepareSeconds:0.0} s, stopped in {StopSeconds:0.0} s, data moved in {MigrationSeconds:0.00} s, new version started in {StartSeconds:0.0} s"
        );

    /// <summary>The last line that matches before the one with this index, or -1.</summary>
    private static int LastIndex(
        IReadOnlyList<ScriptLine> output,
        int before,
        Func<string, bool> matches
    ) =>
        Enumerable
            .Range(0, Math.Max(before, 0))
            .LastOrDefault(index => matches(output[index].Text), -1);

    private static double Round(double seconds) => Math.Round(seconds, 3);

    [GeneratedRegex(@"^\[\d+ s\] ")]
    private static partial Regex ScriptOwn();

    /// <summary>How docker stop reports a container: its progress, or in other versions only the identifier.</summary>
    [GeneratedRegex(@"^\s*Container \S+\s+Stopped|^[0-9a-f]{12,64}\s*$")]
    private static partial Regex ContainerStopped();

    [GeneratedRegex(@"^\[\d+ s\] (Copied|Nothing to copy)")]
    private static partial Regex AboutData();
}
