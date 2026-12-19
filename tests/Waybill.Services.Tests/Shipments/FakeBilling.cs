using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Waybill.Billing.Contracts;
using Waybill.SharedKernel;

namespace Waybill.Services.Tests.Shipments;

/// <summary>
/// The Billing service as a booking sees it. It authorises every payment except one amount, which
/// <see cref="FakePricing"/> quotes for one weight, so a test can provoke a refusal without shared
/// state.
/// </summary>
internal sealed class FakeBilling(IConfiguration configuration, IServiceScopeFactory scopes)
    : FakeService<AuthorizePayment>(configuration, scopes)
{
    public const decimal DeclinedAmount = 26.88m;

    protected override Task DecideAsync(ShipmentId shipmentId, JsonElement request) =>
        request.GetProperty("amount").GetProperty("amount").GetDecimal() == DeclinedAmount
            ? AnswerAsync(new PaymentRefused(shipmentId, "Card expired"))
            : AnswerAsync(new PaymentAuthorized(shipmentId));
}
