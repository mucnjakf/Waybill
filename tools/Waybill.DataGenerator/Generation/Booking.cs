using Waybill.DataGenerator.Rows;
using Waybill.Domain.Common;
using Waybill.Domain.Delivery;

namespace Waybill.DataGenerator.Generation;

/// <summary>What was booked: by whom, for whom, what, how, at what price and in which slot.</summary>
public sealed record Booking(
    string TrackingNumber,
    PartyRow Sender,
    PartyRow Recipient,
    IReadOnlyList<ParcelRow> Parcels,
    ServiceLevel ServiceLevel,
    Money Price,
    PickupSlotRow Slot,
    CourierId Courier
);
