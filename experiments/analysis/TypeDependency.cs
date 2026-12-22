namespace Waybill.Analysis;

/// <summary>
/// A type of one module that depends on a type of another (preregistration §4 and §9.3). Each pair counts once. ThroughContracts
/// tells whether the other type is in the published contracts of its module; if not, it is a boundary violation.
/// </summary>
public sealed record TypeDependency(
    string FromModule,
    string FromType,
    string ToModule,
    string ToType,
    bool ThroughContracts
);
