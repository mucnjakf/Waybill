using System.Reflection;
using ArchUnitNET.Loader;
using Architecture = ArchUnitNET.Domain.Architecture;

namespace Waybill.ArchitectureTests;

/// <summary>
/// The application's assemblies, grouped the way the rules speak of them: the hosts, the shared ones
/// and each module. They are found through the project references, so a new module is covered as soon
/// as a host uses it.
/// </summary>
internal static class WaybillArchitecture
{
    private const string DomainSuffix = ".Domain";

    public static Assembly Kernel { get; } = Assembly.Load("Waybill.SharedKernel");

    public static Assembly[] BuildingBlockAssemblies { get; } =
    [
        Assembly.Load("Waybill.BuildingBlocks.Api"),
        Assembly.Load("Waybill.BuildingBlocks.Application"),
        Assembly.Load("Waybill.BuildingBlocks.Hosting"),
        Assembly.Load("Waybill.BuildingBlocks.Infrastructure"),
    ];

    public static IReadOnlyList<Module> Modules { get; } =
    [
        .. ProjectGraph
            .References.Keys.Where(project =>
                project.EndsWith(DomainSuffix, StringComparison.Ordinal)
            )
            .Order()
            .Select(project => LoadModule(project[..^DomainSuffix.Length])),
    ];

    /// <summary>What is left of the monolith, and the services extracted from it.</summary>
    public static Assembly[] Hosts { get; } =
    [Assembly.Load("Waybill.Api"), .. Modules.Select(module => module.Service).OfType<Assembly>()];

    public static Architecture Architecture { get; } =
        new ArchLoader()
            .LoadAssemblies([
                .. Hosts,
                Kernel,
                .. BuildingBlockAssemblies,
                .. Modules.SelectMany(module => module.Assemblies),
            ])
            .Build();

    public static Module ModuleNamed(string name) => Modules.Single(module => module.Name == name);

    private static Module LoadModule(string prefix)
    {
        return new(
            prefix.Split('.')[^1],
            LoadIfAny($"{prefix}.Contracts"),
            Assembly.Load($"{prefix}.Domain"),
            Assembly.Load($"{prefix}.Application"),
            Assembly.Load($"{prefix}.Infrastructure"),
            Assembly.Load($"{prefix}.Api"),
            LoadIfAny($"{prefix}.Service")
        );
    }

    private static Assembly? LoadIfAny(string project) =>
        ProjectGraph.References.ContainsKey(project) ? Assembly.Load(project) : null;
}
