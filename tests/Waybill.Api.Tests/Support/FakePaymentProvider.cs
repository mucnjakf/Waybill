using Waybill.Billing.Application;
using Waybill.BuildingBlocks.Application.Providers;
using Waybill.SharedKernel;

namespace Waybill.Api.Tests.Support;

/// <summary>
/// Approves every authorisation except one price, so a test can provoke a decline without shared
/// state: one 12.5 kg Express parcel on the regional route costs 14.00 × 1.60 × 1.20 = 26.88.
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
