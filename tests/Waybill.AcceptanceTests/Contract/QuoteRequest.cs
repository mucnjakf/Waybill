using System.Text.Json.Serialization;

namespace Waybill.AcceptanceTests.Contract;

/// <remarks>
/// The locker is left out of the request unless it is used, as by a client that does not know it.
/// </remarks>
public sealed record QuoteRequest(
    RouteEndpoint From,
    RouteEndpoint To,
    ServiceLevel ServiceLevel,
    IReadOnlyList<Parcel> Parcels,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool ToLocker = false
);
