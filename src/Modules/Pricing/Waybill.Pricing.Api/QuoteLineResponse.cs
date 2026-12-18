using Waybill.BuildingBlocks.Api;

namespace Waybill.Pricing.Api;

public sealed record QuoteLineResponse(string Description, MoneyDto Amount);
