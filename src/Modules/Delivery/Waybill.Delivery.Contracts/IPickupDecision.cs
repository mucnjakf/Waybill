using Waybill.SharedKernel;

namespace Waybill.Delivery.Contracts;

/// <summary>
/// Delivery's answer to <see cref="SchedulePickup"/>: <see cref="PickupScheduled"/> or
/// <see cref="PickupRefused"/>.
/// </summary>
public interface IPickupDecision
{
    ShipmentId ShipmentId { get; }
}
