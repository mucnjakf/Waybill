namespace Waybill.Harness;

/// <summary>One trial of the campaign, at its place in the order.</summary>
public sealed record CampaignTrial
{
    /// <summary>Its place in the campaign, from 1.</summary>
    public required int Number { get; init; }

    public required int Round { get; init; }

    public required string Cell { get; init; }

    public required string Stage { get; init; }

    public required LoadScenario Scenario { get; init; }

    /// <summary>The steady rate, or L_max for a ramp, in requests per second.</summary>
    public required double Rate { get; init; }

    public Fault? Fault { get; init; }

    public required int Replicas { get; init; }

    /// <summary>The folder of an attempt at it, in the campaign's folder.</summary>
    public string FolderOf(int attempt) => $"{Number:000}-{Stage}-{Cell}-{attempt}";
}
