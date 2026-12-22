using Mono.Cecil;

namespace Waybill.Analysis;

/// <summary>Reads the types of every module, and which of them the projects leave open to other modules (experiments/analysis/README.md).</summary>
public sealed class ModuleTypeReader(ModuleMap modules, ProjectReferences references)
{
    public IReadOnlyList<ModuleType> Read(IReadOnlyList<string> assemblyFiles)
    {
        List<(string Assembly, string Module, string Name, bool Public, bool Hidden)> types = [];
        foreach (var file in assemblyFiles)
        {
            using var assembly = AssemblyDefinition.ReadAssembly(file);
            var name = assembly.Name.Name;
            types.AddRange(
                from type in assembly.MainModule.GetTypes()
                where DependencyReader.IsWritten(type)
                let module = modules.ModuleOf(name, DependencyReader.NamespaceOf(type), type.Name)
                where module is not null
                select (name, module, type.FullName, IsPublic(type), IsHidden(type))
            );
        }

        var homes = types.Select(type => (type.Assembly, type.Module)).Distinct().ToList();
        return
        [
            .. types.Select(type => new ModuleType(
                type.Module,
                type.Name,
                !type.Hidden
                    && homes.Any(other =>
                        other.Module != type.Module
                        && (
                            other.Assembly == type.Assembly
                            || type.Public && references.CanUse(other.Assembly, type.Assembly)
                        )
                    )
            )),
        ];
    }

    private static bool IsPublic(TypeDefinition type) =>
        type.IsNested ? type.IsNestedPublic && IsPublic(type.DeclaringType) : type.IsPublic;

    /// <summary>Private or protected inside another type, so out of reach even for the same assembly.</summary>
    private static bool IsHidden(TypeDefinition type) =>
        type.IsNested
        && (type.IsNestedPrivate || type.IsNestedFamily || IsHidden(type.DeclaringType));
}
