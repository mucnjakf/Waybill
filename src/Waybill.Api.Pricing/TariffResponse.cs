using Waybill.Api.Common;
using Waybill.Domain.Common;
using Waybill.Domain.Pricing;

namespace Waybill.Api.Pricing;

public sealed record TariffResponse(
    int Id,
    ServiceLevel ServiceLevel,
    TariffZone Zone,
    decimal MinWeightKg,
    decimal MaxWeightKg,
    MoneyDto Price
)
{
    public static TariffResponse From(Tariff tariff) =>
        new(
            tariff.Id.Value,
            tariff.ServiceLevel,
            tariff.Zone,
            tariff.MinWeightKg,
            tariff.MaxWeightKg,
            MoneyDto.From(tariff.Price)
        );
}
