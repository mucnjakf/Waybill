using Waybill.Application.Billing;
using Waybill.BuildingBlocks.Application.Providers;
using Waybill.SharedKernel;

namespace Waybill.Infrastructure.Tests.Support;

internal sealed class FakePaymentProvider : IPaymentProvider
{
    public Task<PaymentAuthorization> AuthorizeAsync(
        ShipmentId shipmentId,
        Money amount,
        CancellationToken cancellationToken
    ) => Task.FromResult<PaymentAuthorization>(new AuthorizationApproved($"AUTH-{shipmentId}"));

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
