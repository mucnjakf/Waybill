using System.Globalization;
using Waybill.Domain.Common;

namespace Waybill.Domain.Pricing;

/// <summary>Calculates a quote from the tariff table.</summary>
public static class PriceCalculator
{
    private const decimal OversizedSurcharge = 0.25m;

    public static Result<Quote> Calculate(
        IReadOnlyCollection<Tariff> tariffs,
        ServiceLevel serviceLevel,
        TariffZone zone,
        IReadOnlyList<ParcelSpec> parcels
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
            if (parcel.IsOversized)
            {
                lines.Add(
                    new QuoteLine(
                        $"Parcel {index + 1}: surcharge for a side over {ParcelSpec.MaxRegularSideCm} cm",
                        tariff.Price.Multiply(OversizedSurcharge)
                    )
                );
            }
        }

        return new Quote(zone, serviceLevel, lines);
    }
}
