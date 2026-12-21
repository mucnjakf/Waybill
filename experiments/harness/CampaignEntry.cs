namespace Waybill.Harness;

/// <summary>One line of the campaign's log.</summary>
public sealed record CampaignEntry
{
    public required int Number { get; init; }

    public required int Attempt { get; init; }

    public required CampaignEvent Event { get; init; }

    public required DateTimeOffset At { get; init; }

    /// <summary>Why an attempt was excluded (preregistration §6.4: every exclusion is logged with its reason).</summary>
    public IReadOnlyList<string> Reasons { get; init; } = [];
}
