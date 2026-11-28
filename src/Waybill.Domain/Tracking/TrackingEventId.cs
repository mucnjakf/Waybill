using Waybill.Domain.Common;

namespace Waybill.Domain.Tracking;

/// <summary>Identifies an entry in a tracking timeline.</summary>
public sealed record TrackingEventId : ISingleValueObject<TrackingEventId, Guid>
{
    private TrackingEventId(Guid value) => Value = value;

    public Guid Value { get; }

    public static TrackingEventId New(DateTimeOffset now) => new(Guid.CreateVersion7(now));

    public static TrackingEventId From(Guid value) => new(value);

    public override string ToString() => Value.ToString();
}
