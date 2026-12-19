using Waybill.Domain.Common;

namespace Waybill.Domain.Pricing;

/// <summary>
/// The factors applied to the base price of a weight band. The switches name every member, so adding a
/// service level or a zone fails the build until its factor is defined.
/// </summary>
public static class PriceFactors
{
    extension(ServiceLevel serviceLevel)
    {
        public decimal PriceFactor =>
            serviceLevel switch
            {
                ServiceLevel.Economy => 0.85m,
                ServiceLevel.Standard => 1.00m,
                ServiceLevel.Express => 1.60m,
            };
    }

    extension(TariffZone zone)
    {
        public decimal PriceFactor =>
            zone switch
            {
                TariffZone.Local => 1.00m,
                TariffZone.Regional => 1.20m,
                TariffZone.National => 1.45m,
                TariffZone.International => 2.20m,
            };
    }
}
