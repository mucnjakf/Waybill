// Prepares and runs the stages for the measurements. See README.md in this folder.

using System.Globalization;
using Waybill.Harness;

const string Usage = """
    Usage, from the repository root:
      dotnet run --project experiments/harness -- check --budgets <file>
      dotnet run --project experiments/harness -- build <s0|s1|s2|all>
      dotnet run --project experiments/harness -- build-times <name> --seed <n> [--rounds <n>]
      dotnet run --project experiments/harness -- seed <s0|s1|s2|all> --budgets <file>
      dotnet run --project experiments/harness -- pools <s0|s1|s2|all> --budgets <file>
      dotnet run --project experiments/harness -- up <s0|s1|s2> --budgets <file> [--replicas <n>] [--tracking-cpus <cpus each>, for scalability]
      dotnet run --project experiments/harness -- load <s0|s1|s2> --budgets <file> --scenario <steady|capacity|scalability> --rate <req/s>
          [--fault <fs1|fs2|fs3>, steady only] [--warmup <s>] [--measure <s>] [--step <s>]
      dotnet run --project experiments/harness -- calibrate <name> --budgets <file> [--estimate <req/s>, to start it] [--warmup <s>] [--measure <s>]
      dotnet run --project experiments/harness -- campaign <name> --budgets <file> [--lmax <req/s> --seed <n>, to start it]
          [--cells <cell,...>] [--trials <n>] [--warmup <s>] [--measure <s>] [--step <s>]
      dotnet run --project experiments/harness -- cut-over prepare --budgets <file> [--extractions <name,...>]
      dotnet run --project experiments/harness -- cut-over run <name> --budgets <file> [--seed <n>, to start it] [--replays <n>] [--extractions <name,...>]
      dotnet run --project experiments/harness -- down <s0|s1|s2>
    """;

var options = Options(args);
var words = args.TakeWhile(argument => !argument.StartsWith("--", StringComparison.Ordinal))
    .ToList();
var stages =
    words.Count > 1
        ? (
            words[1] == "all" ? Stage.All
            : Stage.Find(words[1]) is { } one ? [one]
            : []
        )
        : [];
Budgets? budgets = options.TryGetValue("budgets", out var file) ? Budgets.Load(file) : null;

switch (words.FirstOrDefault())
{
    case "check" when budgets is not null:
        return await CheckAsync(budgets);
    case "build" when stages.Count > 0:
        foreach (var stage in stages)
        {
            await ImageBuild.RunAsync(stage);
        }

        return 0;
    case "build-times" when words.Count == 2 && options.TryGetValue("seed", out var buildSeed):
        await BuildTimes.RunAsync(
            await Campaign.FolderOfAsync(words[1]),
            options.TryGetValue("rounds", out var rounds)
                ? int.Parse(rounds, CultureInfo.InvariantCulture)
                : BuildTimes.Rounds,
            int.Parse(buildSeed, CultureInfo.InvariantCulture)
        );
        return 0;
    case "seed" when stages.Count > 0 && budgets is not null:
        if (await CheckAsync(budgets) != 0)
        {
            return 1;
        }

        foreach (var stage in stages)
        {
            await Seeding.RunAsync(stage, budgets);
            await Pools.ExportAsync(stage, budgets);
        }

        return await ComparePoolsAsync();
    case "pools" when stages.Count > 0 && budgets is not null:
        foreach (var stage in stages)
        {
            await Pools.ExportAsync(stage, budgets);
        }

        return await ComparePoolsAsync();
    case "up" when stages.Count == 1 && budgets is not null:
        var replicas = options.TryGetValue("replicas", out var count)
            ? int.Parse(count, CultureInfo.InvariantCulture)
            : 1;
        if (await CheckAsync(budgets) != 0)
        {
            return 1;
        }

        var tracking = options.TryGetValue("tracking-cpus", out var quota)
            ? TrackingSetup.WithQuota(replicas, double.Parse(quota, CultureInfo.InvariantCulture))
            : TrackingSetup.InPool(replicas);
        await StageLifecycle.UpAsync(stages[0], budgets, tracking);
        return 0;
    case "load"
        when stages.Count == 1
            && budgets is not null
            && options.TryGetValue("scenario", out var scenarioName)
            && Enum.TryParse<LoadScenario>(scenarioName, ignoreCase: true, out var scenario)
            && options.TryGetValue("rate", out var rateText):
        var times = Times();
        if (!times.IsProtocol)
        {
            Console.WriteLine(
                $"Not the protocol's times (warm-up {times.Warmup} s, measured {times.Measure} s, steps {times.Step} s): for trying the harness only."
            );
        }

        var plan = LoadPlan.For(
            scenario,
            double.Parse(rateText, CultureInfo.InvariantCulture),
            times
        );
        if (options.TryGetValue("fault", out var faultName))
        {
            if (
                scenario != LoadScenario.Steady
                || !Enum.TryParse<Fault>(faultName, ignoreCase: true, out var fault)
            )
            {
                Console.Error.WriteLine(Usage);
                return 2;
            }

            plan = plan.WithFault(fault);
        }
        var results = await LoadRun.FolderOfAsync(stages[0], plan);
        if (!await LoadRun.RunAsync(stages[0], budgets, plan, results))
        {
            return 1;
        }

        return TrialReport.Print(stages[0], results).Count == 0 ? 0 : 1;
    case "calibrate" when words.Count == 2 && budgets is not null:
        var folder = await Campaign.FolderOfAsync(words[1]);
        if (!options.TryGetValue("estimate", out var estimate) && !Directory.Exists(folder))
        {
            Console.Error.WriteLine($"{words[1]} is a new calibration: give --estimate.");
            return 2;
        }

        return
            await CheckAsync(budgets) == 0
            && await Calibration.RunAsync(
                folder,
                new CalibrationSettings
                {
                    Estimate = estimate is null
                        ? 0
                        : double.Parse(estimate, CultureInfo.InvariantCulture),
                    Times = Times(),
                    Budgets = budgets,
                }
            )
            ? 0
            : 1;
    case "campaign" when words.Count == 2 && budgets is not null:
        return await RunCampaignAsync(words[1], budgets) ? 0 : 1;
    case "cut-over" when words.Count == 2 && words[1] == "prepare" && budgets is not null:
        if (await CheckAsync(budgets) != 0)
        {
            return 1;
        }

        await CutOverPreparation.RunAsync(await HarnessFolderAsync(), Extractions(), budgets);
        return 0;
    case "cut-over" when words.Count == 3 && words[1] == "run" && budgets is not null:
        return await RunCutOversAsync(words[2], budgets) ? 0 : 1;
    case "down" when stages.Count == 1:
        await StageLifecycle.DownAsync(stages[0]);
        return 0;
    default:
        Console.Error.WriteLine(Usage);
        return 2;
}

// Starts a campaign, or continues it with the order it was started with.
async Task<bool> RunCampaignAsync(string name, Budgets budgets)
{
    var folder = await Campaign.FolderOfAsync(name);
    var file = Path.Combine(folder, Campaign.PlanFile);
    var plan = CampaignPlan.Read(file);
    if (plan is null)
    {
        if (
            !options.TryGetValue("lmax", out var lmax) || !options.TryGetValue("seed", out var seed)
        )
        {
            Console.Error.WriteLine($"{name} is a new campaign: give --lmax and --seed.");
            return false;
        }

        plan = CampaignPlan.Draw(
            CampaignCells(),
            double.Parse(lmax, CultureInfo.InvariantCulture),
            int.Parse(seed, CultureInfo.InvariantCulture),
            Times(),
            budgets
        );
        Directory.CreateDirectory(folder);
        plan.Write(file);
        Console.WriteLine($"Drew the order of {plan.Trials.Count} trials into {file}.");
    }
    else if (!plan.RunsIn(budgets))
    {
        Console.Error.WriteLine($"{name} was started with other budgets; see {file}.");
        return false;
    }

    if (!plan.Times.IsProtocol)
    {
        Console.WriteLine("Not the protocol's times: for trying the harness only.");
    }

    return await CheckAsync(budgets) == 0 && await Campaign.RunAsync(folder, plan);
}

// Starts the replays of the cut-overs, or continues them in the order they were started with.
async Task<bool> RunCutOversAsync(string name, Budgets budgets)
{
    var folder = await Campaign.FolderOfAsync(name);
    var file = Path.Combine(folder, CutOverRun.PlanFile);
    var plan = CutOverPlan.Read(file);
    if (plan is null)
    {
        if (!options.TryGetValue("seed", out var seed))
        {
            Console.Error.WriteLine($"{name} is new: give --seed.");
            return false;
        }

        plan = CutOverPlan.Draw(
            Extractions(),
            options.TryGetValue("replays", out var replays)
                ? int.Parse(replays, CultureInfo.InvariantCulture)
                : CutOverPlan.PreregisteredReplays,
            int.Parse(seed, CultureInfo.InvariantCulture),
            budgets
        );
        Directory.CreateDirectory(folder);
        plan.Write(file);
        Console.WriteLine($"Drew the order of {plan.Replays.Count} replays into {file}.");
    }
    else if (!plan.RunsIn(budgets))
    {
        Console.Error.WriteLine($"{name} was started with other budgets; see {file}.");
        return false;
    }

    return await CheckAsync(budgets) == 0
        && await CutOverRun.RunAsync(await HarnessFolderAsync(), folder, plan);
}

// The preregistered cells, or for trying the harness only some of them, with fewer trials.
IReadOnlyList<CampaignCell> CampaignCells()
{
    IEnumerable<CampaignCell> cells = CampaignCell.Preregistered;
    if (options.TryGetValue("cells", out var names))
    {
        var wanted = names.Split(',');
        cells = cells.Where(cell => wanted.Contains(cell.Name));
    }

    if (options.TryGetValue("trials", out var trials))
    {
        var most = int.Parse(trials, CultureInfo.InvariantCulture);
        cells = cells.Select(cell => cell with { Trials = Math.Min(cell.Trials, most) });
    }

    return [.. cells];
}

// The eight extractions, or for trying the harness only some of them.
IReadOnlyList<Extraction> Extractions() =>
    options.TryGetValue("extractions", out var names)
        ? [.. Extraction.All.Where(extraction => names.Split(',').Contains(extraction.Name))]
        : Extraction.All;

static async Task<string> HarnessFolderAsync() => (await StageFiles.OfAsync(Stage.S0)).Harness;

// The phase lengths from the options, or the protocol's.
LoadTimes Times() =>
    new(
        Seconds("warmup", LoadTimes.Protocol.Warmup),
        Seconds("measure", LoadTimes.Protocol.Measure),
        Seconds("step", LoadTimes.Protocol.Step)
    );

// A phase length from the options, or the protocol's.
int Seconds(string name, int protocol) =>
    options.TryGetValue(name, out var value)
        ? int.Parse(value, CultureInfo.InvariantCulture)
        : protocol;

// Fails if the stages' pools differ: the data set, and so the requests, must be the same in every stage.
static async Task<int> ComparePoolsAsync()
{
    List<PoolRecord> records = [];
    foreach (var stage in Stage.All)
    {
        if (await Pools.ReadAsync(stage) is { } record)
        {
            records.Add(record);
        }
    }

    var differences = Pools.Differences(records);
    foreach (var pool in differences)
    {
        Console.Error.WriteLine($"Problem: the pool {pool} differs between the stages.");
    }

    if (differences.Count == 0)
    {
        Console.WriteLine(
            $"The pools are the same in {string.Join(", ", records.Select(record => record.Stage))}."
        );
    }

    return differences.Count == 0 ? 0 : 1;
}

// Prints how the machine is divided, and fails if the budgets do not fit it.
static async Task<int> CheckAsync(Budgets budgets)
{
    var machineMemoryMiB = (int)(
        long.Parse(
            (await Tools.ReadAsync("docker", ["info", "--format", "{{.MemTotal}}"])).Trim(),
            CultureInfo.InvariantCulture
        ) / (1024 * 1024)
    );
    var machineCpus = int.Parse(
        (await Tools.ReadAsync("docker", ["info", "--format", "{{.NCPU}}"])).Trim(),
        CultureInfo.InvariantCulture
    );
    var plan = new CpuPlan(budgets.Tiers);
    Console.WriteLine(
        $"{budgets.Machine}: Docker has {machineCpus} CPUs and {machineMemoryMiB} MiB."
    );
    foreach (var tier in Enum.GetValues<Tier>())
    {
        var budget = budgets.Tiers.Of(tier);
        Console.WriteLine($"  {tier, -12} CPUs {plan.CpusetOf(tier), -6} {budget.MemoryMiB} MiB");
    }

    foreach (var stage in Stage.All)
    {
        Console.WriteLine(
            $"  {stage.Id}: up to {budgets.ConnectionsOf(stage, 1)} connections, {budgets.ConnectionsOf(stage, budgets.MaxTrackingReplicas)} with {budgets.MaxTrackingReplicas} replicas of {stage.TrackingHost}"
        );
    }

    var problems = budgets.ProblemsOn(machineCpus, machineMemoryMiB);
    foreach (var problem in problems)
    {
        Console.Error.WriteLine($"Problem: {problem}");
    }

    return problems.Count == 0 ? 0 : 1;
}

// The --name value pairs after the words.
static Dictionary<string, string> Options(string[] arguments)
{
    Dictionary<string, string> found = [];
    for (var i = 0; i < arguments.Length - 1; i++)
    {
        if (arguments[i].StartsWith("--", StringComparison.Ordinal))
        {
            found[arguments[i][2..]] = arguments[i + 1];
        }
    }

    return found;
}
