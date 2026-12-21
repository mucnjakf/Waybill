namespace Waybill.Harness;

/// <summary>Which CPUs of the Docker machine each tier gets: consecutive ranges, in the order of <see cref="Tier"/>, from CPU 0.</summary>
public sealed class CpuPlan
{
    private readonly Dictionary<Tier, string> sets = [];

    public CpuPlan(TierBudgets budgets)
    {
        var next = 0;
        foreach (var tier in Enum.GetValues<Tier>())
        {
            var cpus = budgets.Of(tier).Cpus;
            sets[tier] = cpus == 1 ? $"{next}" : $"{next}-{next + cpus - 1}";
            next += cpus;
        }
    }

    /// <summary>The tier's CPUs as Docker's cpuset writes them, for example "4-9".</summary>
    public string CpusetOf(Tier tier) => sets[tier];
}
