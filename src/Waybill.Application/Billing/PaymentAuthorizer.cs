using Microsoft.Extensions.Logging;
using Waybill.Application.Common;
using Waybill.BuildingBlocks.Application.Providers;
using Waybill.Domain.Billing;
using Waybill.SharedKernel;

namespace Waybill.Application.Billing;

/// <summary>
/// The booking saga's billing step: authorises a payment with the provider, and voids the
/// authorisation when the booking cannot go ahead. The payments it creates or changes are saved
/// with the caller's unit of work.
/// </summary>
public sealed partial class PaymentAuthorizer(
    IPaymentRepository payments,
    IPaymentProvider paymentProvider,
    TimeProvider timeProvider,
    ILogger<PaymentAuthorizer> logger
)
{
    public const string ProviderUnavailable = "The payment provider is unavailable.";

    /// <returns>
    /// The authorised payment, or a <see cref="RuleViolation"/> with the reason to reject the
    /// shipment: the provider declined (the declined payment is recorded) or could not be reached.
    /// </returns>
    public async Task<Result<Payment>> AuthorizeAsync(
        ShipmentId shipmentId,
        Money amount,
        CancellationToken cancellationToken
    ) =>
        await paymentProvider.AuthorizeAsync(shipmentId, amount, cancellationToken) switch
        {
            AuthorizationApproved approved => Record(
                Payment.Authorized(
                    shipmentId,
                    amount,
                    approved.ProviderReference,
                    timeProvider.GetUtcNow()
                )
            ),
            AuthorizationDeclined declined => Declined(shipmentId, amount, declined),
            ProviderFailure failure => Unavailable(shipmentId, failure),
        };

    /// <summary>
    /// Voids an authorised payment. If the provider fails, the payment stays authorised, the failure
    /// is logged, and the authorisation expires at the provider.
    /// </summary>
    /// <returns>The status of the payment afterwards.</returns>
    public async Task<PaymentStatus> VoidAsync(
        Payment payment,
        CancellationToken cancellationToken
    ) =>
        await paymentProvider.VoidAsync(payment.ProviderReference!, cancellationToken) switch
        {
            ProviderAccepted => Voided(payment),
            ProviderFailure failure => StillAuthorized(payment, failure),
        };

    private Payment Record(Payment payment)
    {
        payments.Add(payment);
        return payment;
    }

    private RuleViolation Declined(
        ShipmentId shipmentId,
        Money amount,
        AuthorizationDeclined declined
    )
    {
        Record(Payment.Declined(shipmentId, amount, declined.Reason, timeProvider.GetUtcNow()));
        return new RuleViolation(declined.Reason);
    }

    private RuleViolation Unavailable(ShipmentId shipmentId, ProviderFailure failure)
    {
        LogAuthorizationFailed(shipmentId, failure.Error);
        return new RuleViolation(ProviderUnavailable);
    }

    private PaymentStatus Voided(Payment payment)
    {
        payment.Void(timeProvider.GetUtcNow()).OrThrow();
        return payment.Status;
    }

    private PaymentStatus StillAuthorized(Payment payment, ProviderFailure failure)
    {
        LogVoidFailed(payment.Id, failure.Error);
        return payment.Status;
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "The payment provider failed to authorise payment for shipment {ShipmentId}: {Error}"
    )]
    private partial void LogAuthorizationFailed(ShipmentId shipmentId, string error);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "The payment provider failed to void payment {PaymentId}; it stays authorised: {Error}"
    )]
    private partial void LogVoidFailed(PaymentId paymentId, string error);
}
