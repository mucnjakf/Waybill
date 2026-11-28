namespace Waybill.Domain.Pricing;

/// <summary>The physical properties of a parcel that matter for its price.</summary>
public sealed record ParcelSpec(decimal WeightKg, int LengthCm, int WidthCm, int HeightCm);
