using Waybill.BuildingBlocks.Application.Providers;
using Waybill.SharedKernel;

namespace Waybill.Billing.Application;

/// <summary>
/// The external payment provider. Implementations translate transport errors and time-outs into
/// <see cref="ProviderFailure"/> instead of throwing.
/// </summary>
public interface IPaymentProvider
{
    /// <remarks>The shipment identifier is the idempotency key of the authorisation.</remarks>
    Task<PaymentAuthorization> AuthorizeAsync(
        ShipmentId shipmentId,
        Money amount,
        CancellationToken cancellationToken
    );

    Task<ProviderCallResult> CaptureAsync(
        string providerReference,
        Money amount,
        CancellationToken cancellationToken
    );

    Task<ProviderCallResult> VoidAsync(
        string providerReference,
        CancellationToken cancellationToken
    );
}
