namespace Waybill.Harness;

/// <summary>Where a module's tables are in a stage: the database, and the schema within it.</summary>
public sealed record TableLocation(string Database, string Schema)
{
    public string Table(string name) => $"{Schema}.{name}";
}
