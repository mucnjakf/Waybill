using Waybill.Api.Common;

namespace Waybill.Api.Pricing;

public sealed record QuoteLineResponse(string Description, MoneyDto Amount);
