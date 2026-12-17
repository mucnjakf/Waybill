using Waybill.Domain.Common;

namespace Waybill.Infrastructure.Providers.Payments;

internal static class CurrencyCodes
{
    extension(Currency currency)
    {
        /// <summary>The ISO 4217 code the payment provider expects.</summary>
        public string IsoCode =>
            currency switch
            {
                Currency.Eur => "EUR",
            };
    }
}
