using System.Globalization;
using Waybill.BuildingBlocks.Api;
using Waybill.Pricing.Domain;

namespace Waybill.Pricing.Api;

public sealed record QuoteParcelDto(decimal WeightKg, int LengthCm, int WidthCm, int HeightCm)
{
    public const int MaxParcels = 20;

    /// <summary>Validates a list of parcels with Pricing's rules for a single parcel.</summary>
    internal static IReadOnlyList<ParcelSpec>? ToSpecs(
        IReadOnlyList<QuoteParcelDto> parcels,
        string field,
        RequestErrors errors
    )
    {
        if (parcels.Count is 0 or > MaxParcels)
        {
            errors.Add(
                field,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"A request has between 1 and {MaxParcels} parcels."
                )
            );
            return null;
        }

        var valid = parcels
            .Select(
                (parcel, index) =>
                    errors.Valid(
                        string.Create(CultureInfo.InvariantCulture, $"{field}[{index}]"),
                        ParcelSpec.Create(
                            parcel.WeightKg,
                            parcel.LengthCm,
                            parcel.WidthCm,
                            parcel.HeightCm
                        )
                    )
            )
            .ToList();
        return valid.All(parcel => parcel is not null) ? [.. valid.OfType<ParcelSpec>()] : null;
    }
}
