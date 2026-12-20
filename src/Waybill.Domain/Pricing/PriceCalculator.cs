using System.Globalization;
using Waybill.Domain.Common;

namespace Waybill.Domain.Pricing;

/// <summary>Calculates a quote from the tariff table.</summary>
public static class PriceCalculator
{
    public static Result<Quote> Calculate(
        IReadOnlyCollection<Tariff> tariffs,
        ServiceLevel serviceLevel,
        TariffZone zone,
        IReadOnlyList<ParcelSpec> parcels,
        bool toLocker = false
    )
    {
        if (parcels.Count == 0)
        {
            return new RuleViolation("A quote needs at least one parcel.");
        }

        List<QuoteLine> lines = [with(capacity: parcels.Count)];
        for (var index = 0; index < parcels.Count; index++)
        {
            var parcel = parcels[index];
            var tariff = tariffs.FirstOrDefault(t => t.Covers(serviceLevel, zone, parcel.WeightKg));
            if (tariff is null)
            {
                return new RuleViolation(
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"No tariff covers a parcel of {parcel.WeightKg} kg; the maximum is {TariffCatalog.MaxParcelWeightKg} kg."
                    )
                );
            }

            var description = string.Create(
                CultureInfo.InvariantCulture,
                $"Parcel {index + 1}: {parcel.WeightKg} kg, {zone}, {serviceLevel}"
            );
            lines.Add(new QuoteLine(description, tariff.Price));
        }

        var quote = new Quote(zone, serviceLevel, lines);
        return toLocker ? quote.WithLockerDiscount() : quote;
    }
}
