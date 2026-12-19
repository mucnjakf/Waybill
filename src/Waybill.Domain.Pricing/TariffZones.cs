namespace Waybill.Domain.Pricing;

/// <summary>Determines the tariff zone of a route.</summary>
public static class TariffZones
{
    private const int RegionalDistance = 2;

    public static TariffZone Between(RouteEndpoint from, RouteEndpoint to)
    {
        if (from.Country != to.Country)
        {
            return TariffZone.International;
        }

        var regionDistance = Math.Abs(from.PostalCode.Region - to.PostalCode.Region);
        return regionDistance switch
        {
            0 => TariffZone.Local,
            <= RegionalDistance => TariffZone.Regional,
            _ => TariffZone.National,
        };
    }
}
