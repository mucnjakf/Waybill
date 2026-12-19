using Waybill.Domain.Common;

namespace Waybill.Domain.Notifications;

/// <summary>Identifies a notification.</summary>
public sealed record NotificationId : ISingleValueObject<NotificationId, Guid>
{
    private NotificationId(Guid value) => Value = value;

    public Guid Value { get; }

    public static NotificationId New(DateTimeOffset now) => new(Guid.CreateVersion7(now));

    public static NotificationId From(Guid value) => new(value);

    public override string ToString() => Value.ToString();
}
