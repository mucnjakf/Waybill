namespace Waybill.Harness;

/// <summary>One condition of the campaign, run in every stage as often as <see cref="Trials"/> says (preregistration §5.3).</summary>
public sealed record CampaignCell
{
    public required string Name { get; init; }

    public required LoadScenario Scenario { get; init; }

    /// <summary>The steady rate as a share of L_max; 1 for a ramp, which runs from 0.5 to 2.0 × L_max.</summary>
    public required double ShareOfLMax { get; init; }

    public Fault? Fault { get; init; }

    /// <summary>Replicas of the deployable hosting Tracking.</summary>
    public int Replicas { get; init; } = 1;

    public required int Trials { get; init; }

    /// <summary>The cells of preregistration §5.3: 55 trials per stage, 165 in all.</summary>
    public static IReadOnlyList<CampaignCell> Preregistered { get; } =
    [
        new()
        {
            Name = "steady-l1",
            Scenario = LoadScenario.Steady,
            ShareOfLMax = 0.30,
            Trials = 5,
        },
        new()
        {
            Name = "steady-l2",
            Scenario = LoadScenario.Steady,
            ShareOfLMax = 0.60,
            Trials = 10,
        },
        new()
        {
            Name = "steady-l3",
            Scenario = LoadScenario.Steady,
            ShareOfLMax = 0.85,
            Trials = 5,
        },
        new()
        {
            Name = "capacity",
            Scenario = LoadScenario.Capacity,
            ShareOfLMax = 1,
            Trials = 10,
        },
        new()
        {
            Name = "scalability-1",
            Scenario = LoadScenario.Scalability,
            ShareOfLMax = 1,
            Trials = 5,
        },
        new()
        {
            Name = "scalability-2",
            Scenario = LoadScenario.Scalability,
            ShareOfLMax = 1,
            Replicas = 2,
            Trials = 5,
        },
        new()
        {
            Name = "fs1",
            Scenario = LoadScenario.Steady,
            ShareOfLMax = 0.60,
            Fault = Harness.Fault.Fs1,
            Trials = 5,
        },
        new()
        {
            Name = "fs2",
            Scenario = LoadScenario.Steady,
            ShareOfLMax = 0.60,
            Fault = Harness.Fault.Fs2,
            Trials = 5,
        },
        new()
        {
            Name = "fs3",
            Scenario = LoadScenario.Steady,
            ShareOfLMax = 0.60,
            Fault = Harness.Fault.Fs3,
            Trials = 5,
        },
    ];
}
