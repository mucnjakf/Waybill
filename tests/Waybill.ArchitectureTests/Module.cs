using System.Reflection;

namespace Waybill.ArchitectureTests;

/// <summary>
/// A bounded context as the rules see it, one assembly per layer. A context nobody asks anything of
/// has no contracts; one that is still part of the monolith has no service.
/// </summary>
internal sealed record Module(
    string Name,
    Assembly? Contracts,
    Assembly Domain,
    Assembly Application,
    Assembly Infrastructure,
    Assembly Api,
    Assembly? Service
)
{
    /// <summary>What other contexts may not use.</summary>
    public Assembly[] Internals => [Domain, Application, Infrastructure, Api];

    /// <summary>The layers that hold the business logic and its public messages.</summary>
    public Assembly[] BusinessLayers => [.. ContractsIfAny, Domain, Application];

    public Assembly[] Assemblies => [.. ContractsIfAny, .. Internals];

    private Assembly[] ContractsIfAny => Contracts is null ? [] : [Contracts];

    public override string ToString() => Name;
}
