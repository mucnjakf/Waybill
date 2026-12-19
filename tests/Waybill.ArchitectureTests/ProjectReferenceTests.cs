namespace Waybill.ArchitectureTests;

/// <summary>
/// What each project may reference. The compiler does the rest: code cannot use a type of a project
/// that is not referenced. A project of a kind not listed here fails, so a new one needs a rule first.
/// </summary>
public sealed class ProjectReferenceTests
{
    private const string Kernel = "Waybill.SharedKernel";

    private const string BuildingBlocks = "Waybill.BuildingBlocks";

    public static TheoryData<string> AllProjects => [.. ProjectGraph.References.Keys.Order()];

    [Theory]
    [MemberData(nameof(AllProjects))]
    public void A_project_references_only_what_its_layer_may_use(string project) =>
        ProjectGraph
            .References[project]
            .Should()
            .BeSubsetOf(AllowedReferences(project), "those are the references of its layer");

    private static string[] AllowedReferences(string project) =>
        project.Split('.') switch
        {
            [_, "SharedKernel" or "ServiceDefaults"] => [],
            [_, "BuildingBlocks", "Application" or "Api"] => [Kernel],
            [_, "BuildingBlocks", "Infrastructure"] => [Kernel, $"{BuildingBlocks}.Application"],
            [_, "BuildingBlocks", "Hosting"] =>
            [
                "Waybill.ServiceDefaults",
                $"{BuildingBlocks}.Infrastructure",
            ],
            [_, "Api"] =>
            [
                $"{BuildingBlocks}.Hosting",
                .. OfEveryModuleInTheMonolith("Api"),
                .. OfEveryModuleInTheMonolith("Infrastructure"),
            ],
            [_, _, "Contracts"] => [Kernel],
            [_, var module, "Service"] =>
            [
                $"{BuildingBlocks}.Hosting",
                $"Waybill.{module}.Api",
                $"Waybill.{module}.Infrastructure",
            ],
            [_, var module, "Domain"] => [Kernel, $"Waybill.{module}.Contracts"],
            [_, var module, "Application"] =>
            [
                $"{BuildingBlocks}.Application",
                $"Waybill.{module}.Domain",
                .. OfEveryModule("Contracts"),
            ],
            [_, var module, ("Infrastructure" or "Api") and var layer] =>
            [
                $"{BuildingBlocks}.{layer}",
                $"Waybill.{module}.Application",
            ],
            _ => throw new InvalidOperationException($"No rule says what {project} may reference."),
        };

    private static IEnumerable<string> OfEveryModule(string layer) =>
        WaybillArchitecture.Modules.Select(module => $"Waybill.{module.Name}.{layer}");

    /// <summary>A module that has become a service is no longer part of the monolith.</summary>
    private static IEnumerable<string> OfEveryModuleInTheMonolith(string layer) =>
        WaybillArchitecture
            .Modules.Where(module => module.Service is null)
            .Select(module => $"Waybill.{module.Name}.{layer}");
}
