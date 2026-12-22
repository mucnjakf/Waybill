using Waybill.Harness;

namespace Waybill.Analysis;

/// <summary>What a fault reached and how long the system needed afterwards (preregistration §4, §5.3).</summary>
public static class FaultMeasures
{
    /// <summary>The success rate has returned once it is at least this high...</summary>
    private const double Recovered = 0.99;

    /// <summary>...over this long, looked at every second.</summary>
    private const int StretchMilliseconds = 5_000;

    private const int StepMilliseconds = 1_000;

    /// <summary>The operations a fault should not reach.</summary>
    private static IReadOnlyList<Operation> UnaffectedBy(Fault fault) =>
        fault switch
        {
            Fault.Fs1 => [Operation.O1, Operation.O5, Operation.O9, Operation.O10],
            Fault.Fs2 => [Operation.O1, Operation.O3, Operation.O5, Operation.O9, Operation.O10],
            Fault.Fs3 => [Operation.O3, Operation.O5, Operation.O9, Operation.O10],
            _ => throw new ArgumentOutOfRangeException(nameof(fault), fault, null),
        };

    /// <summary>
    /// The share of the unaffected operations started during the fault that succeeded. FS1 and FS2 last from their injection to their
    /// removal, FS3 from the end of the process to the first health check passed. Of the requests the system left unstarted, whose
    /// operation is not recorded, the unaffected operations get their share of the mix.
    /// </summary>
    public static double UnaffectedSuccess(TrialResults trial, Fault fault)
    {
        var record = RecordOf(trial);
        var (from, to) =
            fault == Fault.Fs3
                ? (record.ExitedAt, record.HealthyAt)
                : (record.InjectedAt, record.RemovedAt);
        var start = Milliseconds(from);
        var end = Milliseconds(to);
        var names = UnaffectedBy(fault).Select(operation => operation.ToString()).ToHashSet();
        var requests = trial
            .Requests.Where(request =>
                names.Contains(request.Operation)
                && request.StartedAt >= start
                && request.StartedAt <= end
            )
            .ToList();
        var share =
            UnaffectedBy(fault).Sum(operation => Mix.Steady.PerMille[operation])
            / (double)Mix.BlockSize;
        var unserved =
            share
            * trial
                .Unserved.Where(one => one.Milliseconds >= start && one.Milliseconds <= end)
                .Sum(one => one.Count);
        return requests.Count(request => request.Succeeded) / (requests.Count + unserved);
    }

    /// <summary>
    /// Seconds from the removal of the fault (FS3: the restart) to the first 5 s in which at least 99 % of the affected operation
    /// succeeded: bookings not rejected in FS1, O1 in FS3. FS2 affects no operation of the mix, so it has no recovery time.
    /// </summary>
    public static double? RecoverySeconds(TrialResults trial, Fault fault)
    {
        var record = RecordOf(trial);
        List<(double At, bool Succeeded)> outcomes;
        double removed;
        switch (fault)
        {
            case Fault.Fs1:
                removed = Milliseconds(record.RemovedAt);
                outcomes =
                [
                    .. trial.Bookings.Select(booking =>
                        (
                            (double)booking.CreatedAt.ToUnixTimeMilliseconds(),
                            booking.Status != "Rejected"
                        )
                    ),
                ];
                break;
            case Fault.Fs3:
                removed = Milliseconds(record.RestartedAt);
                outcomes =
                [
                    .. trial
                        .Requests.Where(request => request.Operation == nameof(Operation.O1))
                        .Select(request => (request.StartedAt, request.Succeeded)),
                ];
                break;
            default:
                return null;
        }

        var last = trial.Window.End.ToUnixTimeMilliseconds() - StretchMilliseconds;
        for (var from = removed; from <= last; from += StepMilliseconds)
        {
            var stretch = outcomes
                .Where(one => one.At >= from && one.At < from + StretchMilliseconds)
                .ToList();
            if (
                stretch.Count > 0
                && stretch.Count(one => one.Succeeded) >= Recovered * stretch.Count
            )
            {
                return (from - removed) / 1000;
            }
        }

        return double.PositiveInfinity;
    }

    /// <summary>The success rate of the operations a crash should not reach, by the second they started in, from the end of the process.</summary>
    public static IReadOnlyDictionary<int, double> CrashTimeline(TrialResults trial)
    {
        var crash = Milliseconds(RecordOf(trial).ExitedAt);
        var names = UnaffectedBy(Fault.Fs3).Select(operation => operation.ToString()).ToHashSet();
        return trial
            .Requests.Where(request => names.Contains(request.Operation))
            .GroupBy(request => (int)Math.Floor((request.StartedAt - crash) / 1000))
            .ToDictionary(
                second => second.Key,
                second => second.Average(request => request.Succeeded ? 1.0 : 0.0)
            );
    }

    private static FaultRecord RecordOf(TrialResults trial) =>
        trial.Fault ?? throw new InvalidDataException("The trial recorded no fault.");

    private static double Milliseconds(DateTimeOffset? time) =>
        time is { } known
            ? known.ToUnixTimeMilliseconds()
            : throw new InvalidDataException("The trial's fault has no beginning or no end.");
}
