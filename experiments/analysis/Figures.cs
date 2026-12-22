using Waybill.Harness;

namespace Waybill.Analysis;

/// <summary>Draws a campaign's figures for the thesis, as PNG files at 300 dpi.</summary>
public static class Figures
{
    private static readonly string[] Loads = ["steady-l1", "steady-l2", "steady-l3"];

    /// <param name="trials">The campaign's trials.</param>
    /// <param name="folder">Where the files go.</param>
    /// <param name="note">Printed on every figure if they show no results.</param>
    public static void Draw(IReadOnlyList<TrialMeasures> trials, string folder, string? note)
    {
        Directory.CreateDirectory(folder);
        Save(
            "latency-by-load.png",
            Chart.Dots("p95 latency (ms)", ByLoad(one => one.Service.P95), note: note)
        );
        Save(
            "cost-by-load.png",
            Chart.Dots("Cost (EUR per month)", ByLoad(one => one.EurPerMonth), note: note)
        );
        Save(
            "latency-by-operation.png",
            Chart.Dots(
                "p95 at L2 (ms, logarithmic)",
                [
                    .. Mix
                        .Steady.PerMille.Keys.Order()
                        .Select(operation =>
                            (
                                NameOf(operation),
                                Values("steady-l2", one =>
                                    one.Operations.GetValueOrDefault(operation.ToString())?.P95
                                )
                            )
                        ),
                    ("Booking\ncompleted", Values("steady-l2", one => one.P95BookingMilliseconds)),
                ],
                logarithmic: true,
                note
            )
        );
        Save(
            "throughput.png",
            Chart.Dots(
                "Max. sustainable throughput (requests/s)",
                [
                    ("Steady mix", Values("capacity", one => one.MaxThroughput)),
                    (
                        "Tracking mix,\none replica",
                        Values("scalability-1", one => one.MaxThroughput)
                    ),
                    (
                        "Tracking mix,\ntwo replicas",
                        Values("scalability-2", one => one.MaxThroughput)
                    ),
                ],
                note: note
            )
        );
        Save(
            "latency-under-rising-load.png",
            Chart.Lines(
                "Offered load (requests/s)",
                "p95 latency (ms, logarithmic)",
                MedianLines("capacity", one =>
                    one.Steps.Select(step => (step.Key, step.Value.P95))
                ),
                (100, "SLO: 100 ms"),
                logarithmic: true,
                note
            )
        );
        Save(
            "crash.png",
            Chart.Lines(
                "Seconds since the crash of the container hosting Tracking",
                "Successful requests, other operations (%)",
                MedianLines("fs3", one =>
                    one.CrashTimeline.Where(second => second.Key is >= -10 and <= 30)
                        .Select(second => ((double)second.Key, 100 * second.Value))
                ),
                note: note
            )
        );

        void Save(string name, Chart chart)
        {
            using (chart)
            {
                chart.Save(Path.Combine(folder, name));
            }
        }

        IReadOnlyList<(string, IReadOnlyDictionary<string, IReadOnlyList<double>>)> ByLoad(
            Func<TrialMeasures, double?> value
        ) =>
            [
                .. Loads
                    .Where(load => trials.Any(trial => trial.Trial.Cell == load))
                    .Select(load =>
                        (
                            $"{load[^2..].ToUpperInvariant()} ({trials.First(trial => trial.Trial.Cell == load).Trial.Rate:0.#} requests/s)",
                            Values(load, value)
                        )
                    ),
            ];

        IReadOnlyDictionary<string, IReadOnlyList<double>> Values(
            string cell,
            Func<TrialMeasures, double?> value
        ) =>
            trials
                .Where(trial => trial.Trial.Cell == cell)
                .GroupBy(trial => trial.Trial.Stage)
                .ToDictionary(
                    stage => stage.Key,
                    IReadOnlyList<double> (stage) => [.. stage.Select(value).OfType<double>()]
                );

        // Of every stage, at each place along the bottom, the median over its trials.
        IReadOnlyDictionary<string, IReadOnlyList<(double, double)>> MedianLines(
            string cell,
            Func<TrialMeasures, IEnumerable<(double X, double Y)>> points
        ) =>
            Stage.All.ToDictionary(
                stage => stage.Id,
                IReadOnlyList<(double, double)> (stage) =>
                    [
                        .. trials
                            .Where(trial =>
                                trial.Trial.Cell == cell && trial.Trial.Stage == stage.Id
                            )
                            .SelectMany(points)
                            .GroupBy(point => point.X)
                            .OrderBy(point => point.Key)
                            .Select(point =>
                                (point.Key, Median.Of([.. point.Select(one => one.Y)]))
                            ),
                    ]
            );
    }

    private static string NameOf(Operation operation) =>
        operation switch
        {
            Operation.O1 => "Tracking\ntimeline",
            Operation.O2 => "Get\nshipment",
            Operation.O3 => "Book",
            Operation.O4 => "Cancel",
            Operation.O5 => "Quote",
            Operation.O9 => "Confirm\npickup",
            Operation.O10 => "Delivery\nattempt",
            _ => operation.ToString(),
        };
}
