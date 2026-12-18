using Waybill.Application.Billing;
using Waybill.BuildingBlocks.Application.Providers;
using Waybill.SharedKernel;

namespace Waybill.Application.Tests.Fakes;

/// <summary>Answers with configurable outcomes and records what it was asked to do.</summary>
internal sealed class FakePaymentProvider : IPaymentProvider
{
    public PaymentAuthorization NextAuthorization { get; set; } =
        new AuthorizationApproved("AUTH-1");

    public ProviderCallResult NextCapture { get; set; } = new ProviderAccepted();

    public ProviderCallResult NextVoid { get; set; } = new ProviderAccepted();

    public List<string> Calls { get; } = [];

    public Task<PaymentAuthorization> AuthorizeAsync(
        ShipmentId shipmentId,
        Money amount,
        CancellationToken cancellationToken
    )
    {
        Calls.Add($"authorize {amount.Amount}");
        return Task.FromResult(NextAuthorization);
    }

    public Task<ProviderCallResult> CaptureAsync(
        string providerReference,
        Money amount,
        CancellationToken cancellationToken
    )
    {
        Calls.Add($"capture {providerReference}");
        return Task.FromResult(NextCapture);
    }

    public Task<ProviderCallResult> VoidAsync(
        string providerReference,
        CancellationToken cancellationToken
    )
    {
        Calls.Add($"void {providerReference}");
        return Task.FromResult(NextVoid);
    }
}
