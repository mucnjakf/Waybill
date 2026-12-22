using System.Globalization;
using System.Text.Json;

namespace Waybill.Harness;

/// <summary>
/// The CPU and memory of every container in the measured window, from the raw cAdvisor samples a trial keeps (preregistration §4:
/// core-seconds and mean memory). The system under test is the gateway, the application and the data tier; the load generator,
/// the monitoring and the mock providers are listed but not counted.
/// </summary>
public static class ResourceUse
{
    private const string Cpu = "container_cpu_usage_seconds_total";
    private const string Memory = "container_memory_working_set_bytes";
    private const string ServiceLabel = "container_label_com_docker_compose_service";

    public static IReadOnlyList<ContainerUse> Of(JsonElement cadvisor, MeasuredWindow window)
    {
        var start = window.Start.ToUnixTimeMilliseconds() / 1000.0;
        var end = window.End.ToUnixTimeMilliseconds() / 1000.0;
        var series = cadvisor
            .GetProperty("data")
            .GetProperty("result")
            .EnumerateArray()
            .Select(result => (Labels: result.GetProperty("metric"), Samples: Samples(result)))
            .ToList();
        return
        [
            .. series
                .Where(one =>
                    Label(one.Labels, "__name__") == Cpu
                    && Label(one.Labels, "cpu") is null or "total"
                )
                .Select(cpu =>
                {
                    var name = Label(cpu.Labels, "name") ?? "?";
                    var inWindow = cpu
                        .Samples.Where(sample => sample.Time >= start && sample.Time <= end)
                        .ToList();
                    var memory = series
                        .Where(one =>
                            Label(one.Labels, "__name__") == Memory
                            && Label(one.Labels, "name") == name
                        )
                        .SelectMany(one => one.Samples)
                        .Where(sample => sample.Time >= start && sample.Time <= end)
                        .Select(sample => sample.Value)
                        .DefaultIfEmpty(0)
                        .Average();
                    return new ContainerUse
                    {
                        Container = name,
                        Service = Label(cpu.Labels, ServiceLabel) ?? "",
                        CoreSeconds = Increase(inWindow),
                        MeanMemoryMiB = memory / (1024 * 1024),
                        LongestGapSeconds = LongestGap(
                            inWindow.Select(sample => sample.Time),
                            start,
                            end
                        ),
                    };
                })
                .OrderBy(use => use.Container, StringComparer.Ordinal),
        ];
    }

    /// <summary>
    /// How much a counter grew over the samples. A container's counter starts again from 0 when its process restarts (FS3), so after a
    /// fall the new value is the growth; what the killed process used after its last sample is lost.
    /// </summary>
    private static double Increase(IReadOnlyList<(double Time, double Value)> samples) =>
        samples
            .Zip(
                samples.Skip(1),
                (earlier, later) =>
                    later.Value >= earlier.Value ? later.Value - earlier.Value : later.Value
            )
            .Sum();

    private static double LongestGap(IEnumerable<double> times, double start, double end)
    {
        var previous = start;
        var longest = 0.0;
        foreach (var time in times.Append(end))
        {
            longest = Math.Max(longest, time - previous);
            previous = time;
        }

        return longest;
    }

    private static List<(double Time, double Value)> Samples(JsonElement result) =>
        [
            .. result
                .GetProperty("values")
                .EnumerateArray()
                .Select(pair =>
                    (
                        pair[0].GetDouble(),
                        double.Parse(pair[1].GetString() ?? "0", CultureInfo.InvariantCulture)
                    )
                ),
        ];

    private static string? Label(JsonElement labels, string name) =>
        labels.TryGetProperty(name, out var value) ? value.GetString() : null;
}
