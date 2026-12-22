using System.Text.Json;

namespace Waybill.Harness;

/// <summary>
/// The order of the replays, drawn once and kept in cut-overs.json, so that an interrupted run continues in the same order: every
/// round holds each extraction once, in a random order, as the campaign's rounds do (preregistration §6.3).
/// </summary>
public sealed record CutOverPlan
{
    /// <summary>How often each extraction is replayed (preregistration §7.4).</summary>
    public const int PreregisteredReplays = 5;

    public required int Seed { get; init; }

    public required Budgets Budgets { get; init; }

    public required IReadOnlyList<PlannedReplay> Replays { get; init; }

    public static CutOverPlan Draw(
        IReadOnlyList<Extraction> extractions,
        int replays,
        int seed,
        Budgets budgets
    )
    {
        var random = new Random(seed);
        List<PlannedReplay> order = [];
        for (var round = 1; round <= replays; round++)
        {
            var inRound = extractions.ToArray();
            random.Shuffle(inRound);
            order.AddRange(
                inRound.Select(extraction => new PlannedReplay(
                    order.Count + 1,
                    round,
                    extraction.Name
                ))
            );
        }

        return new CutOverPlan
        {
            Seed = seed,
            Budgets = budgets,
            Replays = order,
        };
    }

    public static CutOverPlan? Read(string file) =>
        File.Exists(file)
            ? JsonSerializer.Deserialize<CutOverPlan>(File.ReadAllText(file), CampaignPlan.Json)
            : null;

    public void Write(string file) =>
        File.WriteAllText(file, JsonSerializer.Serialize(this, CampaignPlan.Json));

    /// <summary>Whether it was started with these budgets: compared as they are written down.</summary>
    public bool RunsIn(Budgets budgets) =>
        JsonSerializer.Serialize(Budgets, CampaignPlan.Json)
        == JsonSerializer.Serialize(budgets, CampaignPlan.Json);
}
