namespace Waybill.Pricing.Contracts;

/// <summary>The weight and the sides of one parcel of a shipment to be quoted.</summary>
public sealed record ParcelMeasurements(decimal WeightKg, int LengthCm, int WidthCm, int HeightCm);
