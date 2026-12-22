using System.Globalization;

namespace Waybill.Analysis;

/// <summary>The campaign's results as rows for the tables of the thesis.</summary>
public static class CampaignTables
{
    /// <summary>Latency and errors of every operation in every trial, reported beside the registered figure over all operations.</summary>
    public static IEnumerable<string> Operations(IEnumerable<TrialMeasures> trials) =>
        [
            "number,cell,stage,operation,p50_ms,p95_ms,p99_ms,error_rate",
            .. trials.SelectMany(trial =>
                trial
                    .Operations.OrderBy(one => one.Key.Length)
                    .ThenBy(one => one.Key, StringComparer.Ordinal)
                    .Select(one =>
                        string.Create(
                            CultureInfo.InvariantCulture,
                            $"{trial.Trial.Number},{trial.Trial.Cell},{trial.Trial.Stage},{one.Key},{one.Value.P50:0.###},{one.Value.P95:0.###},{one.Value.P99:0.###},{one.Value.ErrorRate:0.######}"
                        )
                    )
            ),
        ];

    /// <summary>The median, least and greatest trial value of every measure, per cell and stage.</summary>
    public static IEnumerable<string> Summary(IEnumerable<TrialMeasures> trials) =>
        [
            "cell,stage,measure,trials,median,least,greatest",
            .. trials
                .GroupBy(one => (one.Trial.Cell, one.Trial.Stage))
                .OrderBy(group => group.Key.Cell, StringComparer.Ordinal)
                .ThenBy(group => group.Key.Stage, StringComparer.Ordinal)
                .SelectMany(group =>
                    Measures.SelectMany(measure =>
                    {
                        double[] values = [.. group.Select(measure.Value).OfType<double>().Order()];
                        return values.Length == 0
                            ? Array.Empty<string>()
                            :
                            [
                                string.Create(
                                    CultureInfo.InvariantCulture,
                                    $"{group.Key.Cell},{group.Key.Stage},{measure.Name},{values.Length},{Median.Of(values):0.####},{values[0]:0.####},{values[^1]:0.####}"
                                ),
                            ];
                    })
                ),
        ];

    private static readonly (string Name, Func<TrialMeasures, double?> Value)[] Measures =
    [
        ("p50_ms", one => one.Service.P50),
        ("p95_ms", one => one.Service.P95),
        ("p99_ms", one => one.Service.P99),
        ("error_rate", one => one.Service.ErrorRate),
        ("p95_booking_ms", one => one.P95BookingMilliseconds),
        ("core_s_per_1000", one => one.CoreSecondsPerThousand),
        ("mib_per_1000", one => one.MiBPerThousand),
        ("eur_per_month", one => one.EurPerMonth),
        ("max_throughput", one => one.MaxThroughput),
        ("unaffected_success", one => one.UnaffectedSuccess),
        ("recovery_s", one => one.RecoverySeconds),
        ("stage_start_s", one => one.StageStartSeconds),
    ];
}
