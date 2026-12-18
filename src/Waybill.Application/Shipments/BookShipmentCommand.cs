using Waybill.Delivery.Contracts;
using Waybill.Domain.Shipments;
using Waybill.SharedKernel;

namespace Waybill.Application.Shipments;

public sealed record BookShipmentCommand
{
    public required Party Sender { get; init; }

    public required Party Recipient { get; init; }

    public required IReadOnlyList<Parcel> Parcels { get; init; }

    public required ServiceLevel ServiceLevel { get; init; }

    /// <summary>The slot in which the parcels are collected; it must serve the sender's address.</summary>
    public required PickupSlotId PickupSlotId { get; init; }
}
