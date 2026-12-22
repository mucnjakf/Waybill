using System.Globalization;
using Waybill.Harness;

namespace Waybill.Analysis;

/// <summary>The registered measures of one trial (preregistration §4): the unit of the statistics.</summary>
public sealed record TrialMeasures
{
    public const string Header =
        "number,round,cell,stage,rate,p50_ms,p95_ms,p99_ms,error_rate,core_s_per_1000,mib_per_1000,eur_per_month,bookings,p95_booking_ms,unfinished_bookings,max_throughput,added_replica_eur_per_month,unaffected_success,recovery_s,stage_start_s";

    public required CampaignTrial Trial { get; init; }

    public required Service Service { get; init; }

    /// <summary>The same for every operation on its own, without the requests left unstarted, whose operation is not recorded.</summary>
    public required IReadOnlyDictionary<string, Service> Operations { get; init; }

    /// <summary>The same for every step of a ramp, by its arrival rate; for a steady trial its one rate.</summary>
    public required IReadOnlyDictionary<double, Service> Steps { get; init; }

    public required double CoreSecondsPerThousand { get; init; }

    public required double MiBPerThousand { get; init; }

    public required double EurPerMonth { get; init; }

    public required int Bookings { get; init; }

    public required double P95BookingMilliseconds { get; init; }

    public required int UnfinishedBookings { get; init; }

    /// <summary>In a ramp: the highest step at which the SLO holds, in requests per second; 0 if it holds at none.</summary>
    public double? MaxThroughput { get; init; }

    /// <summary>With two replicas: the monthly cost of the second.</summary>
    public double? AddedReplicaEurPerMonth { get; init; }

    public double? UnaffectedSuccess { get; init; }

    public double? RecoverySeconds { get; init; }

    /// <summary>In FS3: the unaffected success rate of every second, counted from the end of the process.</summary>
    public IReadOnlyDictionary<int, double> CrashTimeline { get; init; } =
        new Dictionary<int, double>();

    public double? StageStartSeconds { get; init; }

    public static TrialMeasures Of(CampaignTrial trial, TrialResults results, PriceList prices)
    {
        var stage = Stage.Find(trial.Stage)
            ?? throw new InvalidDataException($"There is no stage {trial.Stage}.");
        var underTest = results
            .Containers.Where(use =>
                stage.TierOf(use.Service) is Tier.Gateway or Tier.Application or Tier.Data
            )
            .ToList();
        var thousands = results.Window.Requests / 1000.0;
        var coreSeconds = underTest.Sum(use => use.CoreSeconds);
        var memory = underTest.Sum(use => use.MeanMemoryMiB);
        double[] completions =
        [
            .. results.Bookings.Select(booking => booking.CompletionMilliseconds).Order(),
        ];
        var steps = StepsOf(results);
        return new TrialMeasures
        {
            Trial = trial,
            Service = Service.Of(results.Requests, results.Unserved.Sum(one => one.Count)),
            Operations = results
                .Requests.GroupBy(request => request.Operation)
                .ToDictionary(operation => operation.Key, operation => Service.Of(operation, 0)),
            Steps = steps,
            CoreSecondsPerThousand = coreSeconds / thousands,
            MiBPerThousand = memory / thousands,
            EurPerMonth = prices.EurPerMonth(coreSeconds / results.Window.Seconds, memory),
            Bookings = completions.Length,
            P95BookingMilliseconds =
                completions.Length == 0
                    ? double.NaN
                    : completions[(int)Math.Ceiling(0.95 * completions.Length) - 1],
            UnfinishedBookings = completions.Count(double.IsPositiveInfinity),
            MaxThroughput =
                trial.Scenario == LoadScenario.Steady
                    ? null
                    : steps
                        .Where(step => step.Value.MeetsSlo)
                        .Select(step => step.Key)
                        .DefaultIfEmpty(0)
                        .Max(),
            AddedReplicaEurPerMonth =
                trial.Replicas == 2 ? CostOfSecondReplica(stage, results, prices) : null,
            UnaffectedSuccess = trial.Fault is { } fault
                ? FaultMeasures.UnaffectedSuccess(results, fault)
                : null,
            RecoverySeconds = trial.Fault is { } same
                ? FaultMeasures.RecoverySeconds(results, same)
                : null,
            CrashTimeline =
                trial.Fault == Fault.Fs3
                    ? FaultMeasures.CrashTimeline(results)
                    : new Dictionary<int, double>(),
            StageStartSeconds = results.StageStartSeconds,
        };
    }

    private static Dictionary<double, Service> StepsOf(TrialResults results)
    {
        var requests = results.Requests.ToLookup(request => request.Phase);
        return results.Rates.ToDictionary(
            step => step.Value,
            step =>
                Service.Of(
                    requests[step.Key],
                    results.Unserved.Where(one => one.Phase == step.Key).Sum(one => one.Count)
                )
        );
    }

    private static double CostOfSecondReplica(Stage stage, TrialResults results, PriceList prices)
    {
        var second = results.Containers.Single(use =>
            use.Service == stage.TrackingHost
            && use.Container.EndsWith("-2", StringComparison.Ordinal)
        );
        return prices.EurPerMonth(
            second.CoreSeconds / results.Window.Seconds,
            second.MeanMemoryMiB
        );
    }

    public string ToRow() =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"{Trial.Number},{Trial.Round},{Trial.Cell},{Trial.Stage},{Trial.Rate},{Service.P50:0.###},{Service.P95:0.###},{Service.P99:0.###},{Service.ErrorRate:0.######},{CoreSecondsPerThousand:0.####},{MiBPerThousand:0.###},{EurPerMonth:0.###},{Bookings},{P95BookingMilliseconds:0.###},{UnfinishedBookings},{MaxThroughput:0.###},{AddedReplicaEurPerMonth:0.###},{UnaffectedSuccess:0.######},{RecoverySeconds:0.###},{StageStartSeconds:0.###}"
        );
}
