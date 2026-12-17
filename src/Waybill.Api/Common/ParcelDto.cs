using System.Globalization;
using Waybill.Domain.Pricing;
using Waybill.Domain.Shipments;

namespace Waybill.Api.Common;

public sealed record ParcelDto(decimal WeightKg, int LengthCm, int WidthCm, int HeightCm)
{
    public const int MaxParcels = 20;

    public static ParcelDto From(Parcel parcel) =>
        new(parcel.WeightKg, parcel.LengthCm, parcel.WidthCm, parcel.HeightCm);

    /// <summary>Validates a list of parcels with the domain's rules for a single parcel.</summary>
    internal static IReadOnlyList<Parcel>? ToParcels(
        IReadOnlyList<ParcelDto> parcels,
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
                        Parcel.Create(
                            parcel.WeightKg,
                            parcel.LengthCm,
                            parcel.WidthCm,
                            parcel.HeightCm
                        )
                    )
            )
            .ToList();
        return valid.All(parcel => parcel is not null) ? [.. valid.OfType<Parcel>()] : null;
    }

    internal static IReadOnlyList<ParcelSpec>? ToSpecs(
        IReadOnlyList<ParcelDto> parcels,
        string field,
        RequestErrors errors
    ) =>
        ToParcels(parcels, field, errors) is { } valid
            ? [.. valid.Select(p => new ParcelSpec(p.WeightKg, p.LengthCm, p.WidthCm, p.HeightCm))]
            : null;
}
