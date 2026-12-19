using System.Reflection;
using ArchUnitNET.Fluent.Syntax.Elements.Types;
using ArchUnitNET.xUnitV3;
using Wolverine;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using static Waybill.ArchitectureTests.WaybillArchitecture;

namespace Waybill.ArchitectureTests;

/// <summary>
/// The boundaries of the modules, in the monolith and in the services, checked in the compiled code: a
/// module is used by the rest of the application only through its contracts, contracts carry nothing
/// but the shared kernel, and the business logic knows neither the host nor the infrastructure.
/// </summary>
public sealed class ModuleBoundaryTests
{
    /// <summary>
    /// Wolverine's source generator adds a type of the same name to every assembly that uses it, which
    /// would look like a dependency between those assemblies. The handler code it generates into a
    /// host calls the handlers of its modules.
    /// </summary>
    private const string GeneratedNamespaces = @"^(JasperFx|Internal)\.Generated";

    private const string InfrastructureNamespaces =
        @"^(Microsoft\.AspNetCore|Microsoft\.EntityFrameworkCore|Npgsql|Wolverine)(\.|$)";

    public static TheoryData<string> AllModules => [.. Modules.Select(module => module.Name)];

    public static TheoryData<string> ModulesWithContracts =>
        [.. Modules.Where(module => module.Contracts is not null).Select(module => module.Name)];

    [Theory]
    [MemberData(nameof(AllModules))]
    public void A_module_uses_other_modules_only_through_their_contracts(string name)
    {
        var module = ModuleNamed(name);

        TypesIn(module.Assemblies)
            .Should()
            .NotDependOnAny(
                TypesIn([
                    .. Modules.Where(other => other != module).SelectMany(other => other.Internals),
                ])
            )
            .Because("modules interact only through their public contracts")
            .Check(Architecture);
    }

    [Theory]
    [MemberData(nameof(ModulesWithContracts))]
    public void Contracts_carry_only_the_shared_kernel(string name)
    {
        var module = ModuleNamed(name);

        TypesIn([module.Contracts!])
            .Should()
            .NotDependOnAny(
                TypesIn([
                    .. BuildingBlockAssemblies,
                    .. Modules
                        .Where(other => other != module)
                        .SelectMany(other => other.Assemblies),
                    .. module.Internals,
                ])
            )
            .Because("a contract is all another context may see of a module")
            .Check(Architecture);
    }

    [Theory]
    [MemberData(nameof(AllModules))]
    public void The_business_logic_uses_no_infrastructure_library(string name) =>
        TypesIn(ModuleNamed(name).BusinessLayers)
            .And()
            .AreNotAssignableTo(typeof(Saga))
            .Should()
            .NotDependOnAny(Types(true).That().ResideInNamespaceMatching(InfrastructureNamespaces))
            .Because(
                "only a saga, whose base class is the library's, may know the messaging library"
            )
            .Check(Architecture);

    [Fact]
    public void The_shared_assemblies_depend_on_no_module() =>
        TypesIn([Kernel, .. BuildingBlockAssemblies])
            .Should()
            .NotDependOnAny(TypesIn([.. Modules.SelectMany(module => module.Assemblies)]))
            .Because("what every module shares cannot know about any of them")
            .Check(Architecture);

    [Fact]
    public void A_host_only_wires_modules_together() =>
        TypesIn(Hosts)
            .Should()
            .NotDependOnAny(TypesIn([.. Modules.SelectMany(module => module.BusinessLayers)]))
            .Because("a host registers modules and maps their endpoints, and holds no logic")
            .Check(Architecture);

    private static GivenTypesConjunction TypesIn(Assembly[] assemblies) =>
        Types()
            .That()
            .ResideInAssembly(assemblies[0], assemblies[1..])
            .And()
            .DoNotResideInNamespaceMatching(GeneratedNamespaces);
}
