using System.Reflection;

namespace Waybill.ArchitectureTests;

/// <summary>
/// A bounded context as the rules see it: the contracts other contexts may use, and the internals
/// they may not. A context not yet extracted has only its contracts here; its internals are still
/// in the monolith.
/// </summary>
internal sealed record Module(string Name, Assembly? Contracts, Assembly[] Internals)
{
    public Assembly[] Assemblies => [.. Contracts is null ? [] : new[] { Contracts }, .. Internals];

    public bool IsExtracted => Internals.Length > 0;

    public override string ToString() => Name;
}
