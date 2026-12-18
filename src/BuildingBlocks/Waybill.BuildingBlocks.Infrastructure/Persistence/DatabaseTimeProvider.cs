namespace Waybill.BuildingBlocks.Infrastructure.Persistence;

/// <summary>
/// The system clock, truncated to the microseconds PostgreSQL stores. Every timestamp the application
/// takes therefore survives a round trip unchanged, so a response built from memory equals what a
/// later read returns.
/// </summary>
internal sealed class DatabaseTimeProvider : TimeProvider
{
    public override DateTimeOffset GetUtcNow()
    {
        var now = System.GetUtcNow();
        return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMicrosecond));
    }
}
