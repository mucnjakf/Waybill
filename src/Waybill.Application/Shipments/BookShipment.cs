using Waybill.Application.Billing;
using Waybill.Application.Common;
using Waybill.Application.Delivery;
using Waybill.Application.Pricing;
using Waybill.Domain.Billing;
using Waybill.Domain.Common;
using Waybill.Domain.Delivery;
using Waybill.Domain.Pricing;
using Waybill.Domain.Shipments;

namespace Waybill.Application.Shipments;

/// <summary>
/// O3: books a shipment. In the monolith the whole saga runs within the request, calling each
/// context's step in process:
/// <list type="number">
/// <item>Pricing quotes the shipment, which is created as pending;</item>
/// <item>Billing authorises the payment with the provider, outside any database transaction;</item>
/// <item>in one transaction, Delivery reserves the pickup slot and schedules the delivery job, and
/// the shipment is confirmed; the events are dispatched after the commit.</item>
/// </list>
/// A declined or failed authorisation rejects the shipment; a full slot voids the authorisation and
/// rejects it. A rejected shipment is saved and returned too, because rejection is a booking outcome.
/// </summary>
public sealed class BookShipment(
    GetQuote getQuote,
    PaymentAuthorizer paymentAuthorizer,
    PickupScheduler pickupScheduler,
    IShipmentRepository shipments,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider
)
{
    /// <returns>
    /// The confirmed or rejected shipment, or a <see cref="RuleViolation"/> if the request cannot be
    /// booked at all; nothing is saved in that case.
    /// </returns>
    public async Task<Result<Shipment>> ExecuteAsync(
        BookShipmentCommand command,
        CancellationToken cancellationToken
    ) =>
        await pickupScheduler.FindSlotAsync(
            command.PickupSlotId,
            command.Sender.Address.PostalCode,
            cancellationToken
        ) switch
        {
            PickupSlot pickupSlot => await QuoteAsync(command, pickupSlot, cancellationToken),
            RuleViolation violation => violation,
        };

    private async Task<Result<Shipment>> QuoteAsync(
        BookShipmentCommand command,
        PickupSlot pickupSlot,
        CancellationToken cancellationToken
    ) =>
        await getQuote.ExecuteAsync(QuoteQuery(command), cancellationToken) switch
        {
            Quote quote => await BookAsync(command, pickupSlot, quote.Total, cancellationToken),
            RuleViolation violation => violation,
        };

    private async Task<Shipment> BookAsync(
        BookShipmentCommand command,
        PickupSlot pickupSlot,
        Money price,
        CancellationToken cancellationToken
    )
    {
        var shipment = Shipment.Create(
            TrackingNumber.New(),
            command.Sender,
            command.Recipient,
            command.Parcels,
            command.ServiceLevel,
            price,
            timeProvider.GetUtcNow(),
            command.LockerId
        );
        shipments.Add(shipment);

        var authorization = await paymentAuthorizer.AuthorizeAsync(
            shipment.Id,
            price,
            cancellationToken
        );
        await (
            authorization switch
            {
                Payment payment => ScheduleAsync(shipment, payment, pickupSlot, cancellationToken),
                RuleViolation refusal => RejectAsync(shipment, refusal, cancellationToken),
            }
        );
        return shipment;
    }

    private async Task ScheduleAsync(
        Shipment shipment,
        Payment payment,
        PickupSlot pickupSlot,
        CancellationToken cancellationToken
    )
    {
        var scheduling = await ScheduleAndConfirmAsync(shipment, pickupSlot, cancellationToken);
        await (
            scheduling switch
            {
                DeliveryJob => Task.CompletedTask,
                RuleViolation refusal => CompensateAsync(
                    shipment,
                    payment,
                    refusal,
                    cancellationToken
                ),
            }
        );
    }

    /// <summary>
    /// Reserves the pickup and confirms the shipment in one transaction. If the slot is full, the
    /// transaction is rolled back when it is disposed, before the compensation calls the provider.
    /// </summary>
    private async Task<Result<DeliveryJob>> ScheduleAndConfirmAsync(
        Shipment shipment,
        PickupSlot pickupSlot,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        var scheduling = await pickupScheduler.ScheduleAsync(
            shipment.Id,
            shipment.TrackingNumber,
            pickupSlot,
            shipment.LockerId,
            cancellationToken
        );
        await (
            scheduling switch
            {
                DeliveryJob => ConfirmAsync(shipment, transaction, cancellationToken),
                RuleViolation => Task.CompletedTask,
            }
        );
        return scheduling;
    }

    private Task ConfirmAsync(
        Shipment shipment,
        IUnitOfWorkTransaction transaction,
        CancellationToken cancellationToken
    )
    {
        shipment.Confirm(timeProvider.GetUtcNow());
        return transaction.CommitAsync(cancellationToken);
    }

    private async Task CompensateAsync(
        Shipment shipment,
        Payment payment,
        RuleViolation refusal,
        CancellationToken cancellationToken
    )
    {
        await paymentAuthorizer.VoidAsync(payment, cancellationToken);
        await RejectAsync(shipment, refusal, cancellationToken);
    }

    private Task RejectAsync(
        Shipment shipment,
        RuleViolation refusal,
        CancellationToken cancellationToken
    )
    {
        shipment.Reject(refusal.Reason, timeProvider.GetUtcNow());
        return unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static GetQuoteQuery QuoteQuery(BookShipmentCommand command) =>
        new()
        {
            From = new RouteEndpoint(
                command.Sender.Address.PostalCode,
                command.Sender.Address.Country
            ),
            To = new RouteEndpoint(
                command.Recipient.Address.PostalCode,
                command.Recipient.Address.Country
            ),
            ServiceLevel = command.ServiceLevel,
            Parcels =
            [
                .. command.Parcels.Select(parcel => new ParcelSpec(
                    parcel.WeightKg,
                    parcel.LengthCm,
                    parcel.WidthCm,
                    parcel.HeightCm
                )),
            ],
            ToLocker = command.LockerId is not null,
        };
}
