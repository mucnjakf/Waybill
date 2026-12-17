namespace Waybill.AcceptanceTests.Contract;

public sealed record Tariff(
    int Id,
    ServiceLevel ServiceLevel,
    TariffZone Zone,
    decimal MinWeightKg,
    decimal MaxWeightKg,
    Money Price
);
