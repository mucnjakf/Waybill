using System.Text.Json.Serialization;

namespace Waybill.AcceptanceTests.Contract;

/// <remarks>
/// The locker is left out of the request unless it is used, as by a client that does not know it.
/// </remarks>
public sealed record BookShipmentRequest(
    Party Sender,
    Party Recipient,
    IReadOnlyList<Parcel> Parcels,
    ServiceLevel ServiceLevel,
    Guid PickupSlotId,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? LockerId = null
);
