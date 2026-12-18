using System.Reflection;
using ArchUnitNET.Fluent.Syntax.Elements.Types;
using ArchUnitNET.xUnitV3;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using static Waybill.ArchitectureTests.WaybillArchitecture;

namespace Waybill.ArchitectureTests;

/// <summary>
/// The boundaries of the modular monolith: a module is used by the rest of the application only
/// through its contracts, and contracts carry nothing but the shared kernel.
/// </summary>
public sealed class ModuleBoundaryTests
{
    /// <summary>
    /// Wolverine's source generator adds a type of the same name to every assembly that uses it, which
    /// would look like a dependency between those assemblies.
    /// </summary>
    private const string GeneratedNamespace = "JasperFx.Generated";

    public static TheoryData<string> ExtractedModules =>
        [.. Modules.Where(module => module.IsExtracted).Select(module => module.Name)];

    public static TheoryData<string> ModulesWithContracts =>
        [.. Modules.Where(module => module.Contracts is not null).Select(module => module.Name)];

    [Theory]
    [MemberData(nameof(ExtractedModules))]
    public void A_module_depends_on_no_other_context_but_its_contracts(string name)
    {
        var module = ModuleNamed(name);

        TypesIn(module.Assemblies)
            .Should()
            .NotDependOnAny(TypesIn([.. InternalsOfAllBut(module), .. Monolith]))
            .Because("a module sees other contexts only through their contracts")
            .Check(Architecture);
    }

    [Theory]
    [MemberData(nameof(ExtractedModules))]
    public void Other_contexts_use_a_module_only_through_its_contracts(string name)
    {
        var module = ModuleNamed(name);

        TypesIn([.. InternalsOfAllBut(module), .. Monolith])
            .Should()
            .NotDependOnAny(TypesIn(module.Internals))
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
                    .. Monolith,
                ])
            )
            .Because("a contract is all another context may see of a module")
            .Check(Architecture);
    }

    [Fact]
    public void The_shared_assemblies_depend_on_no_context() =>
        TypesIn([Kernel, .. BuildingBlockAssemblies])
            .Should()
            .NotDependOnAny(
                TypesIn([.. Modules.SelectMany(module => module.Assemblies), .. Monolith])
            )
            .Because("what every module shares cannot know about any of them")
            .Check(Architecture);

    private static Assembly[] InternalsOfAllBut(Module module) =>
        [.. Modules.Where(other => other != module).SelectMany(other => other.Internals)];

    private static GivenTypesConjunction TypesIn(Assembly[] assemblies) =>
        Types()
            .That()
            .ResideInAssembly(assemblies[0], assemblies[1..])
            .And()
            .DoNotResideInNamespace(GeneratedNamespace);
}
