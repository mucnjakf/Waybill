using Waybill.Delivery.Contracts;
using Waybill.SharedKernel;

namespace Waybill.Shipments.Application;

/// <summary>
/// The Delivery service, as Shipments asks it and waits for the answer. Without an answer in time,
/// every request fails with a <see cref="BuildingBlocks.Application.ServiceUnavailableException"/>.
/// </summary>
public interface IDelivery
{
    /// <returns>
    /// The slot, if it exists and serves the postal code the parcels are collected from, or the
    /// reason it cannot be booked. Its capacity is not checked.
    /// </returns>
    Task<Result<PickupSlotId>> FindSlotAsync(
        PickupSlotId id,
        PostalCode pickupPostalCode,
        CancellationToken cancellationToken
    );

    /// <returns>
    /// The shipment, if it is delivered to the postal code from now on, or the reason it can no longer
    /// be redirected. Without an answer, Delivery may still have redirected it; asking again is safe.
    /// </returns>
    Task<Result<ShipmentId>> RedirectAsync(
        ShipmentId shipmentId,
        PostalCode deliveryPostalCode,
        CancellationToken cancellationToken
    );

    /// <returns>
    /// The shipment, if its pickup is cancelled, or the reason it can no longer be. Without an answer,
    /// Delivery may still have cancelled the pickup; asking again is safe.
    /// </returns>
    Task<Result<ShipmentId>> CancelPickupAsync(
        ShipmentId shipmentId,
        CancellationToken cancellationToken
    );
}
