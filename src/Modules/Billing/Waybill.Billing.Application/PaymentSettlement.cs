using Microsoft.Extensions.Logging;
using Waybill.Billing.Domain;
using Waybill.BuildingBlocks.Application;
using Waybill.BuildingBlocks.Application.Providers;
using Waybill.Delivery.Contracts;
using Waybill.SharedKernel;
using Waybill.Shipments.Contracts;

namespace Waybill.Billing.Application;

/// <summary>
/// Settles the authorised payment of a shipment: captures it at pickup and voids it when the
/// shipment is cancelled. If the provider fails, the payment stays authorised and the failure is
/// logged; the authorisation then expires at the provider.
/// </summary>
/// <remarks>
/// Events are delivered at least once. A payment that is already settled the way the event asks for is
/// left as it is.
/// </remarks>
public sealed partial class PaymentSettlement(
    IPaymentRepository payments,
    IPaymentProvider paymentProvider,
    PaymentAuthorizer paymentAuthorizer,
    IBillingUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILogger<PaymentSettlement> logger
) : IIntegrationEventHandler<ParcelPickedUp>, IIntegrationEventHandler<ShipmentCancelled>
{
    public async Task HandleAsync(
        ParcelPickedUp integrationEvent,
        CancellationToken cancellationToken
    )
    {
        var payment = await PaymentOfAsync(integrationEvent.ShipmentId, cancellationToken);
        if (payment.Status == PaymentStatus.Captured)
        {
            return;
        }

        EnsureAuthorized(payment);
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
        var payment = await PaymentOfAsync(integrationEvent.ShipmentId, cancellationToken);
        if (payment.Status == PaymentStatus.Voided)
        {
            return;
        }

        EnsureAuthorized(payment);
        await paymentAuthorizer.VoidAsync(payment, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<Payment> PaymentOfAsync(
        ShipmentId shipmentId,
        CancellationToken cancellationToken
    ) =>
        await payments.FindByShipmentAsync(shipmentId, cancellationToken)
        ?? throw new InvalidOperationException($"Confirmed shipment {shipmentId} has no payment.");

    /// <summary>A shipment that was confirmed has an authorised payment until it is settled.</summary>
    private static void EnsureAuthorized(Payment payment)
    {
        if (payment.Status != PaymentStatus.Authorized)
        {
            throw new InvalidOperationException(
                $"Payment {payment.Id} of shipment {payment.ShipmentId} is {payment.Status}, not authorised."
            );
        }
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
