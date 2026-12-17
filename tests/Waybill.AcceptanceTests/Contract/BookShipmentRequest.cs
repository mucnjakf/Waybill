namespace Waybill.AcceptanceTests.Contract;

public sealed record BookShipmentRequest(
    Party Sender,
    Party Recipient,
    IReadOnlyList<Parcel> Parcels,
    ServiceLevel ServiceLevel,
    Guid PickupSlotId
);
