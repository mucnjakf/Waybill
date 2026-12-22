namespace Waybill.Analysis;

/// <summary>A type a person wrote in a module, and whether code of another module could use it as the projects are set up.</summary>
public sealed record ModuleType(string Module, string Name, bool Open);
