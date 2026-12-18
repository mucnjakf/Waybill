using System.Reflection;
using ArchUnitNET.Fluent.Syntax.Elements.Types;
using ArchUnitNET.xUnitV3;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using static Waybill.ArchitectureTests.WaybillArchitecture;

namespace Waybill.ArchitectureTests;

/// <summary>
/// The boundaries of the modular monolith: a module is used by the rest of the application only
/// through its contracts, and its contracts carry nothing but the shared kernel.
/// </summary>
public sealed class ModuleBoundaryTests
{
    /// <summary>
    /// Wolverine's source generator adds a type of the same name to every assembly that uses it, which
    /// would look like a dependency between those assemblies.
    /// </summary>
    private const string GeneratedNamespace = "JasperFx.Generated";

    [Fact]
    public void Pricing_depends_on_no_other_context() =>
        TypesIn([PricingContracts, .. PricingInternals])
            .Should()
            .NotDependOnAny(TypesIn(Monolith))
            .Because("a module depends only on the shared kernel and the building blocks")
            .Check(Architecture);

    [Fact]
    public void Other_contexts_use_Pricing_only_through_its_contracts() =>
        TypesIn(Monolith)
            .Should()
            .NotDependOnAny(TypesIn(PricingInternals))
            .Because("modules interact only through their public contracts")
            .Check(Architecture);

    [Fact]
    public void Pricing_contracts_carry_only_the_shared_kernel() =>
        TypesIn([PricingContracts])
            .Should()
            .NotDependOnAny(TypesIn([.. BuildingBlockAssemblies, .. PricingInternals, .. Monolith]))
            .Because("a contract is all another module may see of Pricing")
            .Check(Architecture);

    [Fact]
    public void The_shared_assemblies_depend_on_no_context() =>
        TypesIn([Kernel, .. BuildingBlockAssemblies])
            .Should()
            .NotDependOnAny(TypesIn([PricingContracts, .. PricingInternals, .. Monolith]))
            .Because("what every module shares cannot know about any of them")
            .Check(Architecture);

    private static GivenTypesConjunction TypesIn(Assembly[] assemblies) =>
        Types()
            .That()
            .ResideInAssembly(assemblies[0], assemblies[1..])
            .And()
            .DoNotResideInNamespace(GeneratedNamespace);
}
