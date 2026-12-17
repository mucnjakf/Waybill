namespace Waybill.DataGenerator.Rows;

/// <summary>One parcel, serialised into the shipment's <c>parcels</c> column as EF Core stores it.</summary>
public sealed record ParcelRow(decimal WeightKg, int LengthCm, int WidthCm, int HeightCm);
