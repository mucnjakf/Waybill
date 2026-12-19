using Microsoft.Extensions.DependencyModel;

namespace Waybill.ArchitectureTests;

/// <summary>
/// The application's projects and the projects each one references, as the build recorded them. Unlike
/// the compiled code, it also holds references that leave no trace there: unused ones, and those used
/// only for constants, which the compiler copies.
/// </summary>
internal static class ProjectGraph
{
    private const string Prefix = "Waybill.";

    /// <summary>Every project the hosts are built from, the hosts included, by name.</summary>
    public static IReadOnlyDictionary<string, string[]> References { get; } = Load();

    private static Dictionary<string, string[]> Load()
    {
        var tests = typeof(ProjectGraph).Assembly.GetName().Name;
        var context = DependencyContext.Load(typeof(ProjectGraph).Assembly)
            ?? throw new InvalidOperationException("The build wrote no dependency file.");

        return context
            .RuntimeLibraries.Where(library =>
                library.Name.StartsWith(Prefix, StringComparison.Ordinal) && library.Name != tests
            )
            .ToDictionary(
                library => library.Name,
                library =>
                    library
                        .Dependencies.Select(dependency => dependency.Name)
                        .Where(name => name.StartsWith(Prefix, StringComparison.Ordinal))
                        .ToArray()
            );
    }
}
