using Waybill.SharedKernel;

namespace Waybill.BuildingBlocks.Api;

public sealed record MoneyDto(decimal Amount, string Currency)
{
    public static MoneyDto From(Money money) => new(money.Amount, money.Currency.IsoCode);
}
