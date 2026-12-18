using Waybill.Application.Common;
using Waybill.Application.Delivery;
using Waybill.Billing.Contracts;
using Waybill.Domain.Delivery;
using Waybill.Domain.Shipments;
using Waybill.Pricing.Contracts;
using Waybill.SharedKernel;

namespace Waybill.Application.Shipments;

/// <summary>
/// O3: books a shipment. In the monolith the whole saga runs within the request, calling each
/// context's step in process:
/// <list type="number">
/// <item>Pricing quotes the shipment, through its contract, and the shipment is created as pending;</item>
/// <item>Billing authorises the payment with the provider, through its contract, and saves it in its
/// own transaction;</item>
/// <item>in one transaction, Delivery reserves the pickup slot and schedules the delivery job, and
/// the shipment is confirmed; the events are dispatched after the commit.</item>
/// </list>
/// A declined or failed authorisation rejects the shipment; a full slot voids the authorisation and
/// rejects it. A rejected shipment is saved and returned too, because rejection is a booking outcome.
/// </summary>
/// <remarks>
/// The payment and the shipment are saved in separate transactions. If the shipment cannot be saved
/// after the payment was authorised, booking voids the authorisation before the failure propagates.
/// A crash between the two still leaves an authorised payment without a shipment, which expires at
/// the provider; the booking saga (S1-08) closes that gap.
/// </remarks>
public sealed class BookShipment(
    IPricing pricing,
    IBilling billing,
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
        await pricing.QuoteAsync(QuoteRequest(command), cancellationToken) switch
        {
            ShipmentQuote quote => await BookAsync(
                command,
                pickupSlot,
                quote.Total,
                cancellationToken
            ),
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
            timeProvider.GetUtcNow()
        );
        shipments.Add(shipment);

        var authorization = await billing.AuthorizeAsync(
            new AuthorizePayment(shipment.Id, price),
            cancellationToken
        );
        await (
            authorization switch
            {
                PaymentAuthorized => ScheduleAsync(shipment, pickupSlot, cancellationToken),
                RuleViolation refusal => RejectAsync(shipment, refusal, cancellationToken),
            }
        );
        return shipment;
    }

    private async Task ScheduleAsync(
        Shipment shipment,
        PickupSlot pickupSlot,
        CancellationToken cancellationToken
    )
    {
        var scheduling = await ScheduleOrReleaseAsync(shipment, pickupSlot, cancellationToken);
        await (
            scheduling switch
            {
                DeliveryJob => Task.CompletedTask,
                RuleViolation refusal => CompensateAsync(shipment, refusal, cancellationToken),
            }
        );
    }

    /// <summary>
    /// Billing has already saved the authorised payment. If the booking then fails to save, the
    /// authorisation is voided before the failure propagates.
    /// </summary>
    private async Task<Result<DeliveryJob>> ScheduleOrReleaseAsync(
        Shipment shipment,
        PickupSlot pickupSlot,
        CancellationToken cancellationToken
    )
    {
        try
        {
            return await ScheduleAndConfirmAsync(shipment, pickupSlot, cancellationToken);
        }
        catch
        {
            await ReleasePaymentAsync(shipment);
            throw;
        }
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
        RuleViolation refusal,
        CancellationToken cancellationToken
    )
    {
        await ReleasePaymentAsync(shipment);
        await RejectAsync(shipment, refusal, cancellationToken);
    }

    /// <summary>
    /// Releasing a payment goes ahead even when the request was cancelled: an authorisation left
    /// behind holds the customer's money until it expires at the provider.
    /// </summary>
    private Task ReleasePaymentAsync(Shipment shipment) =>
        billing.VoidAsync(new VoidPayment(shipment.Id), CancellationToken.None);

    private Task RejectAsync(
        Shipment shipment,
        RuleViolation refusal,
        CancellationToken cancellationToken
    )
    {
        shipment.Reject(refusal.Reason, timeProvider.GetUtcNow());
        return unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static QuoteShipment QuoteRequest(BookShipmentCommand command) =>
        new(
            new RoutePoint(command.Sender.Address.PostalCode, command.Sender.Address.Country),
            new RoutePoint(command.Recipient.Address.PostalCode, command.Recipient.Address.Country),
            command.ServiceLevel,
            [
                .. command.Parcels.Select(parcel => new ParcelMeasurements(
                    parcel.WeightKg,
                    parcel.LengthCm,
                    parcel.WidthCm,
                    parcel.HeightCm
                )),
            ]
        );
}
