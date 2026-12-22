namespace Waybill.Analysis;

/// <summary>Which bounded context a type belongs to, by the rules fixed before the count (experiments/analysis/README.md).</summary>
public abstract class ModuleMap
{
    /// <summary>The six bounded contexts (preregistration §3.1).</summary>
    public static readonly IReadOnlyList<string> Contexts =
    [
        "Shipments",
        "Pricing",
        "Billing",
        "Delivery",
        "Tracking",
        "Notifications",
    ];

    /// <summary>The type's context, or nothing if it belongs to none.</summary>
    /// <param name="assembly">The name of the assembly that defines the type.</param>
    /// <param name="typeNamespace">The namespace, of the outermost type if it is nested.</param>
    /// <param name="type">The name without the namespace.</param>
    public abstract string? ModuleOf(string assembly, string typeNamespace, string type);

    /// <summary>Whether the assembly holds what a module publishes to the others.</summary>
    public virtual bool IsContracts(string assembly) => false;
}
