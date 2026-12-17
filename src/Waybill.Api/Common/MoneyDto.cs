using Waybill.Domain.Common;

namespace Waybill.Api.Common;

public sealed record MoneyDto(decimal Amount, string Currency)
{
    public static MoneyDto From(Money money) => new(money.Amount, money.Currency.IsoCode);
}
