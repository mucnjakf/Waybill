using Microsoft.Extensions.Logging;
using Waybill.Application.Common;
using Waybill.BuildingBlocks.Application;
using Waybill.BuildingBlocks.Application.Providers;
using Waybill.Delivery.Contracts;
using Waybill.Domain.Billing;
using Waybill.SharedKernel;
using Waybill.Shipments.Contracts;

namespace Waybill.Application.Billing;

/// <summary>
/// Settles the authorised payment of a shipment: captures it at pickup and voids it when the
/// shipment is cancelled. If the provider fails, the payment stays authorised and the failure is
/// logged; the authorisation then expires at the provider.
/// </summary>
public sealed partial class PaymentSettlement(
    IPaymentRepository payments,
    IPaymentProvider paymentProvider,
    PaymentAuthorizer paymentAuthorizer,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILogger<PaymentSettlement> logger
) : IIntegrationEventHandler<ParcelPickedUp>, IIntegrationEventHandler<ShipmentCancelled>
{
    public async Task HandleAsync(
        ParcelPickedUp integrationEvent,
        CancellationToken cancellationToken
    )
    {
        var payment = await AuthorizedPaymentAsync(integrationEvent.ShipmentId, cancellationToken);
        var capture = await paymentProvider.CaptureAsync(
            payment.ProviderReference!,
            payment.Amount,
            cancellationToken
        );
        await (
            capture switch
            {
                ProviderAccepted => CaptureAsync(payment, cancellationToken),
                ProviderFailure failure => CaptureFailed(payment, failure),
            }
        );
    }

    public async Task HandleAsync(
        ShipmentCancelled integrationEvent,
        CancellationToken cancellationToken
    )
    {
        var payment = await AuthorizedPaymentAsync(integrationEvent.ShipmentId, cancellationToken);
        await paymentAuthorizer.VoidAsync(payment, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>A shipment that was confirmed has an authorised payment until it is settled.</summary>
    private async Task<Payment> AuthorizedPaymentAsync(
        ShipmentId shipmentId,
        CancellationToken cancellationToken
    )
    {
        var payment = await payments.FindByShipmentAsync(shipmentId, cancellationToken)
            ?? throw new InvalidOperationException(
                $"Confirmed shipment {shipmentId} has no payment."
            );
        return payment.Status == PaymentStatus.Authorized
            ? payment
            : throw new InvalidOperationException(
                $"Payment {payment.Id} of shipment {shipmentId} is {payment.Status}, not authorised."
            );
    }

    private Task CaptureAsync(Payment payment, CancellationToken cancellationToken)
    {
        payment.Capture(timeProvider.GetUtcNow()).OrThrow();
        return unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private Task CaptureFailed(Payment payment, ProviderFailure failure)
    {
        LogCaptureFailed(payment.Id, failure.Error);
        return Task.CompletedTask;
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "The payment provider failed to capture payment {PaymentId}; it stays authorised: {Error}"
    )]
    private partial void LogCaptureFailed(PaymentId paymentId, string error);
}
