namespace Waybill.Analysis;

/// <summary>S1 and S2: a module is a set of projects, Waybill.&lt;Context&gt;.*.</summary>
public sealed class ProjectModules : ModuleMap
{
    public override string? ModuleOf(string assembly, string typeNamespace, string type) =>
        assembly.Split('.') is ["Waybill", var context, ..] && Contexts.Contains(context)
            ? context
            : null;

    public override bool IsContracts(string assembly) =>
        assembly.EndsWith(".Contracts", StringComparison.Ordinal);
}
