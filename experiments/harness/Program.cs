// Prepares and runs the stages for the measurements. See README.md in this folder.

using System.Globalization;
using Waybill.Harness;

const string Usage = """
    Usage, from the repository root:
      dotnet run --project experiments/harness -- check --budgets <file>
      dotnet run --project experiments/harness -- build <s0|s1|s2|all>
      dotnet run --project experiments/harness -- seed <s0|s1|s2|all> --budgets <file>
      dotnet run --project experiments/harness -- up <s0|s1|s2> --budgets <file> [--replicas <n>]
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
    case "seed" when stages.Count > 0 && budgets is not null:
        if (await CheckAsync(budgets) != 0)
        {
            return 1;
        }

        foreach (var stage in stages)
        {
            await Seeding.RunAsync(stage, budgets);
        }

        return 0;
    case "up" when stages.Count == 1 && budgets is not null:
        var replicas = options.TryGetValue("replicas", out var count)
            ? int.Parse(count, CultureInfo.InvariantCulture)
            : 1;
        if (await CheckAsync(budgets) != 0)
        {
            return 1;
        }

        await StageLifecycle.UpAsync(stages[0], budgets, replicas);
        return 0;
    case "down" when stages.Count == 1:
        await StageLifecycle.DownAsync(stages[0]);
        return 0;
    default:
        Console.Error.WriteLine(Usage);
        return 2;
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
