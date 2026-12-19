using Waybill.Domain.Common;

namespace Waybill.Domain.Pricing;

/// <summary>One priced item of a quote.</summary>
public sealed record QuoteLine(string Description, Money Amount);
