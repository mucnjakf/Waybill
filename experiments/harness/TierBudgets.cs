namespace Waybill.Harness;

/// <summary>A budget for every tier. Each one is required, so that no tier can be forgotten.</summary>
public sealed record TierBudgets
{
    public required TierBudget Load { get; init; }

    public required TierBudget Monitoring { get; init; }

    public required TierBudget Data { get; init; }

    public required TierBudget Gateway { get; init; }

    public required TierBudget Application { get; init; }

    public TierBudget Of(Tier tier) =>
        tier switch
        {
            Tier.Load => Load,
            Tier.Monitoring => Monitoring,
            Tier.Data => Data,
            Tier.Gateway => Gateway,
            Tier.Application => Application,
            _ => throw new ArgumentOutOfRangeException(
                nameof(tier),
                tier,
                "There is no such tier."
            ),
        };
}
