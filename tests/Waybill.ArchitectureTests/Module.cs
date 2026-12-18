using System.Reflection;

namespace Waybill.ArchitectureTests;

/// <summary>
/// A bounded context as the rules see it: the contracts other contexts may use, if it has any, and
/// the internals they may not.
/// </summary>
internal sealed record Module(string Name, Assembly? Contracts, Assembly[] Internals)
{
    public Assembly[] Assemblies => [.. Contracts is null ? [] : new[] { Contracts }, .. Internals];

    public override string ToString() => Name;
}
