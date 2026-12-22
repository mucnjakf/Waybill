namespace Waybill.Analysis;

/// <summary>S0: a module is a folder, so a type belongs to the context that is a segment of its namespace.</summary>
/// <param name="shared">
/// The context of types in common folders, by their name, only for the sensitivity check: the repositories and table mappings, which
/// S0 keeps in common folders and S1 in the modules. Empty for the registered count.
/// </param>
public sealed class FolderModules(IReadOnlyDictionary<string, string> shared) : ModuleMap
{
    public override string? ModuleOf(string assembly, string typeNamespace, string type) =>
        typeNamespace.Split('.').FirstOrDefault(Contexts.Contains)
        ?? shared.GetValueOrDefault(type);
}
