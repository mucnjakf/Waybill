using Waybill.Application.Billing;
using Waybill.Application.Common.Providers;
using Waybill.Domain.Common;

namespace Waybill.Api.Tests.Support;

/// <summary>
/// Approves every authorisation except one price, which <see cref="FakePricing"/> quotes for one
/// weight, so a test can provoke a decline without shared state.
/// </summary>
public sealed class FakePaymentProvider : IPaymentProvider
{
    public const decimal DeclinedAmount = 26.88m;

    public Task<PaymentAuthorization> AuthorizeAsync(
        ShipmentId shipmentId,
        Money amount,
        CancellationToken cancellationToken
    ) =>
        Task.FromResult<PaymentAuthorization>(
            amount.Amount == DeclinedAmount
                ? new AuthorizationDeclined("Card expired")
                : new AuthorizationApproved($"AUTH-{shipmentId}")
        );

    public Task<ProviderCallResult> CaptureAsync(
        string providerReference,
        Money amount,
        CancellationToken cancellationToken
    ) => Task.FromResult<ProviderCallResult>(new ProviderAccepted());

    public Task<ProviderCallResult> VoidAsync(
        string providerReference,
        CancellationToken cancellationToken
    ) => Task.FromResult<ProviderCallResult>(new ProviderAccepted());
}
