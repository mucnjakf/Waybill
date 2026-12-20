using Waybill.Domain.Common;

namespace Waybill.Domain.Pricing;

/// <summary>The calculated price of a shipment, itemised per parcel and discount.</summary>
public sealed record Quote(
    TariffZone Zone,
    ServiceLevel ServiceLevel,
    IReadOnlyList<QuoteLine> Lines
)
{
    private const decimal LockerDiscount = 0.10m;

    public Money Total => Lines.Aggregate(Money.Zero, (total, line) => total.Add(line.Amount));

    /// <summary>The same quote for a delivery to a parcel locker, with the discount as its last line.</summary>
    public Quote WithLockerDiscount() =>
        this with
        {
            Lines =
            [
                .. Lines,
                new QuoteLine(
                    "Discount for the delivery to a locker",
                    Total.Multiply(-LockerDiscount)
                ),
            ],
        };
}
