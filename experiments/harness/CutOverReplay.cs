using System.Diagnostics;
using System.Globalization;
using System.Text.Json;

namespace Waybill.Harness;

/// <summary>
/// Replays one cut-over (preregistration §7.4): starts the old version from its seed state, probes the affected operations from beside
/// it, runs the cut-over script of the new version, and takes the downtime from the probes that failed.
/// </summary>
public static class CutOverReplay
{
    private const string Prober = "wbh-k6-cut-over";

    /// <summary>Enough for every probe in flight if none is answered, twice over.</summary>
    private const int Users = 2 * CutOverTimes.ProbesPerSecond * CutOverTimes.RequestTimeoutSeconds;

    public static async Task<CutOverRecord> RunAsync(
        string harness,
        string results,
        Extraction extraction,
        PlannedReplay replay,
        int attempt,
        Budgets budgets
    )
    {
        Directory.CreateDirectory(results);
        var from = VersionFiles.Of(harness, extraction.From);
        var to = VersionFiles.Of(harness, extraction.To);
        var record = new CutOverRecord
        {
            Replay = replay,
            Attempt = attempt,
            Excluded = [],
            Extraction = extraction,
            ScriptStarted = DateTimeOffset.UtcNow,
            FromBuild = ReadFile<BuildRecord>(from.Images),
            ToBuild = ReadFile<BuildRecord>(to.Images),
            SeedData = ReadFile<SeedRecord>(from.Seed),
            Environment = await TrialEnvironment.ReadAsync(harness),
            Machine = budgets.Machine,
        };
        try
        {
            await StartAsync(from, to, budgets);
            record = await MeasureAsync(harness, results, extraction, from, to, budgets, record);
        }
        catch (InvalidOperationException failure)
        {
            record = record with { Excluded = [.. record.Excluded, failure.Message] };
        }
        finally
        {
            await RemoveProberAsync();
            await CutOverSystem.DownAsync();
        }

        await File.WriteAllTextAsync(
            Path.Combine(results, CutOverRun.RecordFile),
            JsonSerializer.Serialize(record, CampaignPlan.Json)
        );
        return record;
    }

    /// <summary>The old version from its seed state, with nothing else running that publishes the same ports.</summary>
    private static async Task StartAsync(VersionFiles from, VersionFiles to, Budgets budgets)
    {
        foreach (var stage in Stage.All)
        {
            await LoadRun.RemoveAsync(stage);
            await StageLifecycle.DownAsync(stage);
        }

        await RemoveProberAsync();
        await CutOverSystem.DownAsync();
        await DataVolume.ReplaceAsync(from.SeedVolume, CutOverSystem.DataVolume);
        var system = new CutOverSystem(from);
        await system.ConfigureAsync(budgets);
        await new CutOverSystem(to).ConfigureAsync(budgets);
        await system.UpAsync([]);
    }

    private static async Task<CutOverRecord> MeasureAsync(
        string harness,
        string results,
        Extraction extraction,
        VersionFiles from,
        VersionFiles to,
        Budgets budgets,
        CutOverRecord record
    )
    {
        await StartProbesAsync(harness, results, extraction, from, budgets);
        await Task.Delay(
            TimeSpan.FromSeconds(CutOverTimes.WarmupSeconds + CutOverTimes.BeforeSeconds)
        );

        List<ScriptLine> output = [];
        var started = DateTimeOffset.UtcNow;
        var clock = Stopwatch.StartNew();
        string? failure = null;
        try
        {
            await Tools.WatchAsync(
                await ShellAsync(),
                ["deploy/cut-over.sh", extraction.Module],
                line =>
                {
                    lock (output)
                    {
                        output.Add(new ScriptLine(clock.Elapsed.TotalSeconds, line));
                    }

                    return Task.CompletedTask;
                },
                to.Folder,
                // The mock providers are not part of the system, so the cut-over must not replace them for a rebuilt image.
                new Dictionary<string, string>
                {
                    ["EXTERNAL_SYSTEMS_IMAGE"] = EnvFile.Read(from.Env)["EXTERNAL_SYSTEMS_IMAGE"],
                }
            );
        }
        catch (InvalidOperationException problem)
        {
            failure = problem.Message;
        }

        var ended = clock.Elapsed.TotalSeconds;
        await File.WriteAllLinesAsync(
            Path.Combine(results, "cut-over.log"),
            output.Select(line =>
                string.Create(CultureInfo.InvariantCulture, $"{line.At:0.000} {line.Text}")
            )
        );
        if (failure is null)
        {
            await Task.Delay(TimeSpan.FromSeconds(CutOverTimes.AfterSeconds));
        }

        var probes = await StopProbesAsync(results);
        await File.WriteAllTextAsync(
            Path.Combine(results, "containers.txt"),
            await new CutOverSystem(to).StatusAsync()
        );
        if (failure is not null)
        {
            return record with { ScriptStarted = started, Excluded = [failure] };
        }

        var (sent, dropped) = Probe.Read(probes);
        var downtime = Downtime.Of(sent, dropped, started);
        return record with
        {
            ScriptStarted = started,
            Downtime = downtime,
            Phases = CutOverPhases.From(output, ended),
            Excluded = downtime.Problems,
        };
    }

    private static async Task StartProbesAsync(
        string harness,
        string results,
        Extraction extraction,
        VersionFiles from,
        Budgets budgets
    )
    {
        // The data set is the same in every version, so the pools of S0 hold for all of them.
        var pools = await Pools.ReadAsync(Stage.S0);
        if (pools is null || pools.Rows["shipments"] != budgets.Shipments)
        {
            throw new InvalidOperationException(
                $"The probes need the pools of a data set of {budgets.Shipments} shipments: run seed s0 first"
            );
        }

        var plan = Path.Combine(results, "plan.json");
        await File.WriteAllTextAsync(
            plan,
            JsonSerializer.Serialize(
                new
                {
                    BaseUrl = $"http://{Stage.Gateway}:{EnvFile.Read(from.Env)["GATEWAY_PORT"]}",
                    CutOverTimes.RequestTimeoutSeconds,
                    Rate = CutOverTimes.ProbesPerSecond,
                    CutOverTimes.MostSeconds,
                    Users,
                    extraction.Operations,
                },
                CampaignPlan.Json
            )
        );
        await Tools.ReadAsync(
            "docker",
            [
                "create",
                "--name",
                Prober,
                "--network",
                $"{CutOverSystem.Project}_aspire",
                "--cpuset-cpus",
                new CpuPlan(budgets.Tiers).CpusetOf(Tier.Load),
                "--memory",
                $"{budgets.Tiers.Load.MemoryMiB}m",
                "--workdir",
                LoadRun.Home,
                "--env",
                "K6_CSV_TIME_FORMAT=unix_milli",
                LoadRun.K6Image,
                "run",
                "--quiet",
                "--no-color",
                "--out",
                "csv=probes.csv.gz",
                "cut-over.js",
            ]
        );
        var load = Path.Combine(harness, "load");
        await CopyInAsync(Path.Combine(load, "cut-over.js"), "cut-over.js");
        await CopyInAsync(Path.Combine(load, "operations.js"), "operations.js");
        await CopyInAsync(plan, "plan.json");
        await CopyInAsync(
            (await StageFiles.OfAsync(Stage.S0)).Pools + Path.DirectorySeparatorChar + ".",
            "pools"
        );
        await Tools.ReadAsync("docker", ["start", Prober]);
    }

    /// <summary>Stops k6 the way Ctrl+C does, so that it writes everything it has recorded, and returns the file.</summary>
    private static async Task<string> StopProbesAsync(string results)
    {
        await Tools.ReadAsync("docker", ["kill", "--signal", "INT", Prober]);
        await Tools.ReadAsync("docker", ["wait", Prober]);
        var file = Path.Combine(results, "probes.csv.gz");
        await Tools.ReadAsync("docker", ["cp", $"{Prober}:{LoadRun.Home}/probes.csv.gz", file]);
        return file;
    }

    private static async Task CopyInAsync(string source, string target) =>
        await Tools.ReadAsync("docker", ["cp", source, $"{Prober}:{LoadRun.Home}/{target}"]);

    private static async Task RemoveProberAsync()
    {
        var existing = await Tools.ReadAsync(
            "docker",
            ["ps", "--all", "--quiet", "--filter", $"name=^{Prober}$"]
        );
        if (existing.Trim().Length > 0)
        {
            await Tools.ReadAsync("docker", ["rm", "--force", Prober]);
        }
    }

    /// <summary>
    /// The shell of the cut-over scripts. On Windows a program named bash is the one of the Windows subsystem for Linux, so there it
    /// is Git's.
    /// </summary>
    private static async Task<string> ShellAsync()
    {
        if (!OperatingSystem.IsWindows())
        {
            return "bash";
        }

        var git = (await Tools.ReadAsync("git", ["--exec-path"])).Trim();
        return Path.GetFullPath(Path.Combine(git, "..", "..", "..", "bin", "bash.exe"));
    }

    private static T ReadFile<T>(string file) =>
        File.Exists(file)
            ? JsonSerializer.Deserialize<T>(File.ReadAllText(file), CampaignPlan.Json)
                ?? throw new InvalidDataException($"{file} is empty.")
            : throw new InvalidOperationException(
                $"{file} is missing: run the cut-over prepare command first."
            );
}
