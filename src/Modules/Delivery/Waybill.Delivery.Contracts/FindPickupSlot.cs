using Waybill.SharedKernel;

namespace Waybill.Delivery.Contracts;

/// <summary>
/// Asks Delivery whether a pickup slot exists and serves the postal code the parcels are collected
/// from. The answer is a <see cref="Result{T}"/> of <see cref="PickupSlotFound"/>, or the reason the
/// slot cannot be booked. Capacity is not checked: it is reserved by <see cref="SchedulePickup"/>.
/// </summary>
public sealed record FindPickupSlot(PickupSlotId PickupSlotId, PostalCode PickupPostalCode);
