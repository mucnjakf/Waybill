namespace Waybill.Api.Delivery;

/// <summary>What the courier reports after a delivery attempt.</summary>
public enum AttemptResult
{
    /// <summary>Handed over; <c>receivedBy</c> names who took the parcels.</summary>
    Delivered,

    /// <summary>Not handed over; <c>reason</c> says why.</summary>
    Failed,

    /// <summary>Placed in the locker the shipment was booked to.</summary>
    PlacedInLocker,
}
