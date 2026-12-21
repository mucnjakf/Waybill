namespace Waybill.Harness;

/// <summary>The resource tiers of preregistration §6.2. Each has its own CPU pool and memory limit, the same in every stage.</summary>
public enum Tier
{
    Load,
    Monitoring,
    Data,
    Gateway,
    Application,
}
