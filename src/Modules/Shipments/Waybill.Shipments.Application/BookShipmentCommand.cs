using Waybill.Delivery.Contracts;
using Waybill.SharedKernel;
using Waybill.Shipments.Domain;

namespace Waybill.Shipments.Application;

public sealed record BookShipmentCommand
{
    public required Party Sender { get; init; }

    public required Party Recipient { get; init; }

    public required IReadOnlyList<Parcel> Parcels { get; init; }

    public required ServiceLevel ServiceLevel { get; init; }

    /// <summary>The slot in which the parcels are collected; it must serve the sender's address.</summary>
    public required PickupSlotId PickupSlotId { get; init; }

    /// <summary>The locker to deliver to; none for a delivery to the recipient's address.</summary>
    public LockerId? LockerId { get; init; }
}
