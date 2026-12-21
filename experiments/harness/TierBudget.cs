namespace Waybill.Harness;

/// <summary>The CPUs and memory of one tier.</summary>
public sealed record TierBudget
{
    /// <summary>Whole CPUs of the Docker machine, given to the tier as a cpuset of its own.</summary>
    public required int Cpus { get; init; }

    /// <summary>Memory of the whole tier, divided evenly among its containers. In the data tier it is PostgreSQL's alone, so that the database has the same in every stage.</summary>
    public required int MemoryMiB { get; init; }
}
