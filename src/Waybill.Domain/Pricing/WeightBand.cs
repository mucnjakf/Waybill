namespace Waybill.Domain.Pricing;

/// <summary>A weight range (exclusive lower bound, inclusive upper bound) with its base price in euros.</summary>
public sealed record WeightBand(decimal MinKg, decimal MaxKg, decimal BasePrice);
