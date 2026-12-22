using System.Globalization;
using System.Text.Json;

namespace Waybill.Harness;

/// <summary>
/// Runs a trial's load with k6 in a container of its own, on the stage's network and in the load generator's CPU pool and memory
/// (preregistration §6.1, §6.2). The script, the plan and the pools are copied into the container and the results copied out, so
/// that no folder of this machine is shared with it. Results go to a folder under experiments/harness/results, named after the trial.
/// </summary>
public static class LoadRun
{
    public const string K6Image = "grafana/k6:2.4.0";

    /// <summary>The folder of the k6 image that its user may write to.</summary>
    public const string Home = "/home/k6";

    private static readonly JsonSerializerOptions Indented = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
    };

    /// <summary>The folder of a trial run on its own: experiments/harness/results/&lt;stage&gt;-&lt;scenario&gt;-&lt;time&gt;.</summary>
    public static async Task<string> FolderOfAsync(Stage stage, LoadPlan plan) =>
        Path.Combine(
            (await StageFiles.OfAsync(stage)).Harness,
            "results",
            string.Create(
                CultureInfo.InvariantCulture,
                $"{stage.Id}-{plan.Scenario.ToString().ToLowerInvariant()}-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss}"
            )
        );

    /// <summary>
    /// Runs the plan against the running stage, with its results in the folder given, which must not exist yet. Returns false, and
    /// leaves no folder, if the trial could not run on the stage as it is.
    /// </summary>
    public static async Task<bool> RunAsync(
        Stage stage,
        Budgets budgets,
        LoadPlan plan,
        string results
    )
    {
        var files = (await StageFiles.OfAsync(stage)).Built(stage);
        var pools = await Pools.ReadAsync(stage);
        var fresh = File.Exists(files.Fresh)
            ? JsonSerializer.Deserialize<FreshStart>(
                await File.ReadAllTextAsync(files.Fresh),
                Indented
            )
            : null;
        IReadOnlyList<string> problems =
            pools is null ? [$"{stage.Id} has no pools yet: run the pools command first."]
            : fresh is null
                ?
                [
                    $"{stage.Id} has not been started from its seed state since its last trial: run the up command first.",
                ]
            : plan.Fault is not null && fresh.Tracking.Replicas != 1
                ?
                [
                    $"A fault scenario runs with one replica of {stage.TrackingHost} (§5.3), but {stage.Id} runs {fresh.Tracking.Replicas}.",
                ]
            : (plan.Scenario == LoadScenario.Scalability) != (fresh.Tracking.CpusEach is not null)
                ?
                [
                    $"The scalability scenario, and only it, holds each replica of {stage.TrackingHost} to a CPU quota (§5.3): start the stage with --tracking-cpus for it, without for the others.",
                ]
            :
            [
                .. plan.ProblemsWith(pools),
                .. plan.ProblemsWithMemory(budgets.Tiers.Load.MemoryMiB),
            ];
        foreach (var problem in problems)
        {
            Console.Error.WriteLine($"Problem: {problem}");
        }

        if (problems.Count > 0)
        {
            return false;
        }

        File.Delete(files.Fresh);
        var compose = new Compose(stage, files);
        var started = DateTimeOffset.UtcNow;
        var trial = Path.GetFileName(results);
        Directory.CreateDirectory(results);
        var input = Path.Combine(results, "plan.json");
        await File.WriteAllTextAsync(
            input,
            JsonSerializer.Serialize(
                Input(
                    plan,
                    EnvFile.Read(files.Env)["GATEWAY_PORT"],
                    EnvFile.Read(files.Env)["EXTERNAL_SYSTEMS_PORT"]
                ),
                Indented
            )
        );

        var container = ContainerOf(stage);
        await RemoveAsync(stage);
        var cpus = new CpuPlan(budgets.Tiers).CpusetOf(Tier.Load);
        await Tools.ReadAsync(
            "docker",
            [
                "create",
                "--name",
                container,
                "--network",
                await compose.NetworkAsync(),
                "--cpuset-cpus",
                cpus,
                "--memory",
                $"{budgets.Tiers.Load.MemoryMiB}m",
                "--workdir",
                Home,
                "--env",
                "K6_CSV_TIME_FORMAT=unix_milli",
                K6Image,
                "run",
                "--no-color",
                "--out",
                "csv=requests.csv.gz",
                "waybill.js",
            ]
        );
        Task<FaultRecord>? crash = null;
        try
        {
            foreach (var script in new[] { "waybill.js", "operations.js" })
            {
                await CopyInAsync(Path.Combine(files.Harness, "load", script), container, script);
            }

            await CopyInAsync(input, container, "plan.json");
            await CopyInAsync(files.Pools + Path.DirectorySeparatorChar + ".", container, "pools");
            Console.WriteLine(
                $"Running {trial}: {plan.Phases.Count} phases, {plan.Planned} requests planned, k6 on CPUs {cpus}."
            );
            await Tools.WatchAsync("docker", ["start", "--attach", container], line =>
            {
                if (
                    plan.Fault?.Fault == Fault.Fs3
                    && crash is null
                    && line.Contains(Crash.Marker, StringComparison.Ordinal)
                )
                {
                    crash = Crash.RunAsync(stage);
                }

                return Task.CompletedTask;
            });
        }
        finally
        {
            foreach (var output in new[] { "summary.json", "requests.csv.gz" })
            {
                await Tools.ReadAsync(
                    "docker",
                    ["cp", $"{container}:{Home}/{output}", Path.Combine(results, output)]
                );
            }

            await RemoveAsync(stage);
        }

        var finished = DateTimeOffset.UtcNow;
        if (plan.Fault is { } injected)
        {
            await WriteFaultAsync(injected, crash, results);
        }

        await TrialTelemetry.CollectAsync(stage, files, results, fresh!.StartedAt);
        List<string> images = [K6Image, .. Monitoring.Images];
        Dictionary<string, string> digests = [];
        foreach (var image in images)
        {
            digests[image] = (
                await Tools.ReadAsync(
                    "docker",
                    ["image", "inspect", "--format", "{{index .RepoDigests 0}}", image]
                )
            ).Trim();
        }

        var record = new
        {
            Trial = trial,
            Build = Read<BuildRecord>(files.Images),
            SeedData = Read<SeedRecord>(files.Seed),
            Environment = await TrialEnvironment.ReadAsync(files.Harness),
            Stage = stage.Id,
            Scenario = plan.Scenario.ToString(),
            plan.Rate,
            Mix = plan.Mix.Name,
            Fault = plan.Fault?.Fault.ToString(),
            fresh.Tracking,
            StageStartedAt = fresh.StartedAt,
            StageStartSeconds = fresh.StartSeconds,
            plan.Planned,
            Started = started,
            Finished = finished,
            Images = digests,
            Machine = budgets.Machine,
            LoadCpus = cpus,
            Pools = pools!.Sha256,
        };
        await File.WriteAllTextAsync(
            Path.Combine(results, "trial.json"),
            JsonSerializer.Serialize(record, Indented)
        );
        return true;
    }

    private static T Read<T>(string file) =>
        JsonSerializer.Deserialize<T>(File.ReadAllText(file), Indented)
        ?? throw new InvalidDataException($"{file} is empty.");

    /// <summary>When the fault happened, as faults.json; fails the trial if the fault did not happen.</summary>
    private static async Task WriteFaultAsync(
        FaultPlan fault,
        Task<FaultRecord>? crash,
        string results
    )
    {
        var events = FaultEvents.From(Path.Combine(results, "requests.csv.gz"));
        var record = fault.Fault switch
        {
            Fault.Fs3 => crash is null
                ? throw new InvalidOperationException("k6 never asked for the kill.")
                : await crash with
                {
                    InjectedAt = events.GetValueOrDefault("kill-requested"),
                },
            Fault.Fs1 or Fault.Fs2 => new FaultRecord
            {
                Fault = fault.Fault.ToString(),
                InjectedAt = events.TryGetValue("injected", out var injected)
                    ? injected
                    : throw new InvalidOperationException("k6 did not inject the fault."),
                RemovedAt = events.TryGetValue("removed", out var removed)
                    ? removed
                    : throw new InvalidOperationException("k6 did not remove the fault."),
            },
            _ => throw new ArgumentOutOfRangeException(nameof(fault), fault.Fault, null),
        };
        await File.WriteAllTextAsync(
            Path.Combine(results, "faults.json"),
            JsonSerializer.Serialize(record, Indented)
        );
    }

    /// <summary>The load generator's container while a trial of the stage runs.</summary>
    public static string ContainerOf(Stage stage) => $"wbh-k6-{stage.Id}";

    /// <summary>What the script reads from plan.json.</summary>
    private static object Input(LoadPlan plan, string gatewayPort, string mockPort)
    {
        var block = plan.Mix.Block();
        var seen = new Dictionary<Operation, int>();
        var rank = block
            .Select(operation =>
            {
                var count = seen.GetValueOrDefault(operation);
                seen[operation] = count + 1;
                return count;
            })
            .ToList();
        return new
        {
            BaseUrl = $"http://{Stage.Gateway}:{gatewayPort}",
            Mix.BlockSize,
            Block = block.Select(operation => operation.ToString()),
            Rank = rank,
            PerMille = plan.Mix.PerMille.ToDictionary(
                share => share.Key.ToString(),
                share => share.Value
            ),
            LoadPlan.RequestTimeoutSeconds,
            Fault = plan.Fault is { } fault
                ? new
                {
                    Kind = fault.Fault.ToString().ToLowerInvariant(),
                    fault.StartSeconds,
                    fault.Seconds,
                    ControlUrl = $"http://{Stage.MockServices[0]}:{mockPort}",
                    KillMarker = Crash.Marker,
                }
                : null,
            Phases = plan.Phases.Select(phase => new
            {
                phase.Name,
                phase.PerMinute,
                phase.StartSeconds,
                phase.Seconds,
                phase.Measured,
                phase.Offset,
                phase.Positions,
                ReadyUsers = plan.ReadyUsersOf(phase),
                MostUsers = LoadPlan.MostUsers(phase),
            }),
        };
    }

    private static async Task CopyInAsync(string source, string container, string target) =>
        await Tools.ReadAsync("docker", ["cp", source, $"{container}:{Home}/{target}"]);

    /// <summary>Removes the stage's load generator, also one left running by an interrupted trial.</summary>
    public static async Task RemoveAsync(Stage stage)
    {
        var container = ContainerOf(stage);
        var existing = await Tools.ReadAsync(
            "docker",
            ["ps", "--all", "--quiet", "--filter", $"name=^{container}$"]
        );
        if (existing.Trim().Length > 0)
        {
            await Tools.ReadAsync("docker", ["rm", "--force", container]);
        }
    }
}
