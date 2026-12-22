using Mono.Cecil;

namespace Waybill.Analysis;

/// <summary>The module of every type by its name alone, to find the types of S1 in S0, where they are in common folders.</summary>
public static class TypeNames
{
    /// <summary>Names that occur in more than one module, such as DependencyInjection, are left out.</summary>
    public static IReadOnlyDictionary<string, string> ModulesOf(
        IEnumerable<string> assemblyFiles,
        ModuleMap modules
    )
    {
        List<(string Type, string Module)> found = [];
        foreach (var file in assemblyFiles)
        {
            using var assembly = AssemblyDefinition.ReadAssembly(file);
            found.AddRange(
                assembly
                    .MainModule.Types.Where(type => !type.Name.StartsWith('<'))
                    .Select(type =>
                        (type.Name, modules.ModuleOf(assembly.Name.Name, type.Namespace, type.Name))
                    )
                    .Where(type => type.Item2 is not null)
                    .Select(type => (type.Name, type.Item2!))
            );
        }

        return found
            .GroupBy(type => type.Type)
            .Where(type => type.Select(one => one.Module).Distinct().Count() == 1)
            .ToDictionary(type => type.Key, type => type.First().Module);
    }
}
