using Waybill.Billing.Application;
using Waybill.BuildingBlocks.Application.Providers;
using Waybill.SharedKernel;

namespace Waybill.Services.Tests.Billing;

/// <summary>Approves every authorisation except one amount, so a test can provoke a decline.</summary>
internal sealed class FakePaymentProvider : IPaymentProvider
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
