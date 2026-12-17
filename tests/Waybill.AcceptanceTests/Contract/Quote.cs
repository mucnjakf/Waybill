namespace Waybill.AcceptanceTests.Contract;

public sealed record Quote(
    TariffZone Zone,
    ServiceLevel ServiceLevel,
    IReadOnlyList<QuoteLine> Lines,
    Money Total
);
