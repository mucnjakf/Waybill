namespace Waybill.Domain.Common;

public static class CurrencyCodes
{
    extension(Currency currency)
    {
        /// <summary>The ISO 4217 code of the currency.</summary>
        public string IsoCode =>
            currency switch
            {
                Currency.Eur => "EUR",
            };
    }
}
