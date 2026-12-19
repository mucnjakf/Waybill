using System.Reflection;
using ArchUnitNET.Loader;
using Architecture = ArchUnitNET.Domain.Architecture;

namespace Waybill.ArchitectureTests;

/// <summary>
/// The application's assemblies, grouped the way the rules speak of them: the host, the shared ones
/// and each module. They are found through the project references, so a new module is covered as soon
/// as the host uses it.
/// </summary>
internal static class WaybillArchitecture
{
    private const string DomainSuffix = ".Domain";

    public static Assembly Host { get; } = Assembly.Load("Waybill.Api");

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

    public static Architecture Architecture { get; } =
        new ArchLoader()
            .LoadAssemblies([
                Host,
                Kernel,
                .. BuildingBlockAssemblies,
                .. Modules.SelectMany(module => module.Assemblies),
            ])
            .Build();

    public static Module ModuleNamed(string name) => Modules.Single(module => module.Name == name);

    private static Module LoadModule(string prefix)
    {
        var contracts = $"{prefix}.Contracts";
        return new(
            prefix.Split('.')[^1],
            ProjectGraph.References.ContainsKey(contracts) ? Assembly.Load(contracts) : null,
            Assembly.Load($"{prefix}.Domain"),
            Assembly.Load($"{prefix}.Application"),
            Assembly.Load($"{prefix}.Infrastructure"),
            Assembly.Load($"{prefix}.Api")
        );
    }
}
