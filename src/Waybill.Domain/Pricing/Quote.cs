using Waybill.Domain.Common;

namespace Waybill.Domain.Pricing;

/// <summary>The calculated price of a shipment, itemised per parcel and surcharge.</summary>
public sealed record Quote(
    TariffZone Zone,
    ServiceLevel ServiceLevel,
    IReadOnlyList<QuoteLine> Lines
)
{
    public Money Total => Lines.Aggregate(Money.Zero, (total, line) => total.Add(line.Amount));
}
