using System.Text.Json;

namespace Waybill.Harness;

/// <summary>
/// The resources of one machine: CPU pools and memory per tier, connection pool sizes per process, and the size of the data set.
/// The values for the Mac are fixed at calibration and recorded in docs/calibration.md (preregistration §6.2).
/// </summary>
public sealed record Budgets
{
    /// <summary>Which machine and what for, written into every trial's metadata.</summary>
    public required string Machine { get; init; }

    public required TierBudgets Tiers { get; init; }

    /// <summary>The pool size of every application process, by stage and service.</summary>
    public required IReadOnlyDictionary<
        string,
        IReadOnlyDictionary<string, int>
    > PoolSizes { get; init; }

    /// <summary>RabbitMQ's memory, on top of the data tier, whose memory is PostgreSQL's alone in every stage. Only S2 has a broker (docs/deviations.md, 21 Dec 2026).</summary>
    public required int BrokerMemoryMiB { get; init; }

    /// <summary>PostgreSQL's limit, the same in every stage (preregistration §3.5).</summary>
    public required int PostgresMaxConnections { get; init; }

    /// <summary>The number of shipments in the data set (docs/deviations.md: larger than 100,000, fixed at calibration).</summary>
    public required int Shipments { get; init; }

    /// <summary>The most replicas of the deployable hosting Tracking that a trial may start (preregistration §5.3).</summary>
    public required int MaxTrackingReplicas { get; init; }

    /// <summary>The CPU quota of each replica of the deployable hosting Tracking in the scalability scenario, fixed at calibration from L_max (preregistration §5.4).</summary>
    public required double TrackingReplicaCpus { get; init; }

    /// <summary>Connections PostgreSQL keeps for superusers, which applications cannot use.</summary>
    public const int ReservedConnections = 3;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        ReadCommentHandling = JsonCommentHandling.Skip,
    };

    public static Budgets Load(string file) =>
        JsonSerializer.Deserialize<Budgets>(File.ReadAllText(file), Json)
        ?? throw new InvalidDataException($"{file} holds no budgets.");

    public int PoolSizeOf(Stage stage, AppProcess process) =>
        PoolSizes.TryGetValue(stage.Id, out var sizes)
        && sizes.TryGetValue(process.Service, out var size)
            ? size
            : throw new InvalidDataException($"No pool size for {process.Service} in {stage.Id}.");

    /// <summary>The most connections a stage can open, with the deployable hosting Tracking at this many replicas.</summary>
    public int ConnectionsOf(Stage stage, int trackingReplicas) =>
        stage.Processes.Sum(process =>
            process.ConnectionsAt(PoolSizeOf(stage, process))
            * (process.Service == stage.TrackingHost ? trackingReplicas : 1)
        );

    /// <summary>What is wrong with these budgets on a Docker machine with this many CPUs. Empty if nothing is.</summary>
    public IReadOnlyList<string> ProblemsOn(int machineCpus, int machineMemoryMiB)
    {
        List<string> problems = [];
        var tiers = Enum.GetValues<Tier>().Select(Tiers.Of).ToList();
        if (tiers.Any(tier => tier.Cpus < 1 || tier.MemoryMiB < 1))
        {
            problems.Add("Every tier needs at least one CPU and some memory.");
        }

        var cpus = tiers.Sum(tier => tier.Cpus);
        var memory = tiers.Sum(tier => tier.MemoryMiB) + BrokerMemoryMiB;
        if (memory > machineMemoryMiB)
        {
            problems.Add(
                $"The tiers and the broker take {memory} MiB, but Docker has {machineMemoryMiB}."
            );
        }

        if (cpus > machineCpus)
        {
            problems.Add($"The tiers take {cpus} CPUs, but Docker has {machineCpus}.");
        }

        if (
            TrackingReplicaCpus <= 0
            || MaxTrackingReplicas * TrackingReplicaCpus > Tiers.Application.Cpus
        )
        {
            problems.Add(
                $"{MaxTrackingReplicas} replicas of {TrackingReplicaCpus} CPUs each do not fit the application tier's {Tiers.Application.Cpus} CPUs."
            );
        }

        foreach (var stage in Stage.All)
        {
            var missing = stage.Processes.Where(process =>
                !(PoolSizes.GetValueOrDefault(stage.Id)?.ContainsKey(process.Service) ?? false)
            );
            problems.AddRange(
                missing.Select(process => $"No pool size for {process.Service} in {stage.Id}.")
            );
        }

        if (problems.Count > 0)
        {
            return problems;
        }

        // The same total in every stage (PLAN decision 15). A process with messaging opens an odd number, so one apart is allowed.
        var totals = Stage.All.ToDictionary(
            stage => stage.Id,
            stage => ConnectionsOf(stage, trackingReplicas: 1)
        );
        if (totals.Values.Max() - totals.Values.Min() > 1)
        {
            problems.Add(
                $"The stages open different numbers of connections: {string.Join(", ", totals.Select(total => $"{total.Key} {total.Value}"))}."
            );
        }

        var usable = PostgresMaxConnections - ReservedConnections;
        foreach (var stage in Stage.All)
        {
            var most = ConnectionsOf(stage, MaxTrackingReplicas);
            if (most > usable)
            {
                problems.Add(
                    $"{stage.Id} with {MaxTrackingReplicas} replicas of {stage.TrackingHost} can open {most} connections, but PostgreSQL allows {usable}."
                );
            }
        }

        return problems;
    }
}
