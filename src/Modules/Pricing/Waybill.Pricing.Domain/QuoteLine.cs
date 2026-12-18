using Waybill.SharedKernel;

namespace Waybill.Pricing.Domain;

/// <summary>One priced item of a quote.</summary>
public sealed record QuoteLine(string Description, Money Amount);
