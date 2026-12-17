namespace Waybill.AcceptanceTests.Contract;

public sealed record QuoteRequest(
    RouteEndpoint From,
    RouteEndpoint To,
    ServiceLevel ServiceLevel,
    IReadOnlyList<Parcel> Parcels
);
