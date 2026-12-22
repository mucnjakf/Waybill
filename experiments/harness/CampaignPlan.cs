using System.Text.Json;
using System.Text.Json.Serialization;

namespace Waybill.Harness;

/// <summary>
/// The order of a campaign's trials, drawn once and kept in campaign.json, so that a campaign continued after an interruption runs the
/// same trials in the same order. Randomised multiple interleaved trials (preregistration §6.3): round r holds every cell with at least
/// r trials, the cells in a random order, and each cell runs once in every stage, the stages in a random order of their own.
/// </summary>
public sealed record CampaignPlan
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    /// <summary>The same, one object per line.</summary>
    public static readonly JsonSerializerOptions Line = new(Json) { WriteIndented = false };

    /// <summary>The highest rate at which S0 meets the SLO, from calibration (preregistration §5.4).</summary>
    public required double LMax { get; init; }

    /// <summary>The seed of the order.</summary>
    public required int Seed { get; init; }

    public required LoadTimes Times { get; init; }

    /// <summary>The budgets the campaign runs in; a campaign is continued only in the same.</summary>
    public required Budgets Budgets { get; init; }

    public required IReadOnlyList<CampaignTrial> Trials { get; init; }

    public static CampaignPlan Draw(
        IReadOnlyList<CampaignCell> cells,
        double lmax,
        int seed,
        LoadTimes times,
        Budgets budgets
    )
    {
        var random = new Random(seed);
        List<CampaignTrial> trials = [];
        var rounds = cells.Max(cell => cell.Trials);
        for (var round = 1; round <= rounds; round++)
        {
            var inRound = cells.Where(cell => cell.Trials >= round).ToArray();
            random.Shuffle(inRound);
            foreach (var cell in inRound)
            {
                var stages = Stage.All.ToArray();
                random.Shuffle(stages);
                trials.AddRange(
                    stages.Select(stage => new CampaignTrial
                    {
                        Number = trials.Count + 1,
                        Round = round,
                        Cell = cell.Name,
                        Stage = stage.Id,
                        Scenario = cell.Scenario,
                        Rate = Math.Round(cell.ShareOfLMax * lmax, 2),
                        Fault = cell.Fault,
                        Replicas = cell.Replicas,
                    })
                );
            }
        }

        return new CampaignPlan
        {
            LMax = lmax,
            Seed = seed,
            Times = times,
            Budgets = budgets,
            Trials = trials,
        };
    }

    /// <summary>The load of one of its trials.</summary>
    public LoadPlan LoadOf(CampaignTrial trial)
    {
        var plan = LoadPlan.For(trial.Scenario, trial.Rate, Times);
        return trial.Fault is { } fault ? plan.WithFault(fault) : plan;
    }

    /// <summary>How one of its trials runs the deployable hosting Tracking: with the quota in the scalability scenario.</summary>
    public TrackingSetup TrackingOf(CampaignTrial trial) =>
        trial.Scenario == LoadScenario.Scalability
            ? TrackingSetup.WithQuota(trial.Replicas, Budgets.TrackingReplicaCpus)
            : TrackingSetup.InPool(trial.Replicas);

    public static CampaignPlan? Read(string file) =>
        File.Exists(file)
            ? JsonSerializer.Deserialize<CampaignPlan>(File.ReadAllText(file), Json)
            : null;

    public void Write(string file) => File.WriteAllText(file, JsonSerializer.Serialize(this, Json));

    /// <summary>Whether the campaign runs in these budgets: compared as they are written down.</summary>
    public bool RunsIn(Budgets budgets) =>
        JsonSerializer.Serialize(Budgets, Json) == JsonSerializer.Serialize(budgets, Json);
}
