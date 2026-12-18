using Waybill.Application.Common;
using Waybill.Billing.Contracts;
using Waybill.Delivery.Contracts;
using Waybill.Domain.Shipments;
using Waybill.Pricing.Contracts;
using Waybill.SharedKernel;

namespace Waybill.Application.Shipments;

/// <summary>
/// O3: books a shipment. In the modular monolith the booking still runs within the request, asking
/// each module for its step through its contract:
/// <list type="number">
/// <item>Delivery checks that the pickup slot exists and serves the sender's address;</item>
/// <item>Pricing quotes the shipment, and the shipment is created as pending;</item>
/// <item>Billing authorises the payment with the provider and saves it in its own transaction;</item>
/// <item>Delivery reserves the pickup and schedules the delivery job in its own transaction;</item>
/// <item>the shipment is confirmed and saved; its events are published after the commit.</item>
/// </list>
/// A declined or failed authorisation rejects the shipment; a full slot voids the authorisation and
/// rejects it. A rejected shipment is saved and returned too, because rejection is a booking outcome.
/// </summary>
/// <remarks>
/// The payment, the pickup and the shipment are saved in separate transactions. If a later step
/// fails, booking undoes the earlier ones before the failure propagates: it cancels the pickup and
/// voids the authorisation. A crash between the saves still leaves a reserved pickup or an authorised
/// payment without a shipment; the booking saga (S1-08) closes that gap.
/// </remarks>
public sealed class BookShipment(
    IPricing pricing,
    IBilling billing,
    IDelivery delivery,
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
        await delivery.FindSlotAsync(
            new FindPickupSlot(command.PickupSlotId, command.Sender.Address.PostalCode),
            cancellationToken
        ) switch
        {
            PickupSlotFound => await QuoteAsync(command, cancellationToken),
            RuleViolation violation => violation,
        };

    private async Task<Result<Shipment>> QuoteAsync(
        BookShipmentCommand command,
        CancellationToken cancellationToken
    ) =>
        await pricing.QuoteAsync(QuoteRequest(command), cancellationToken) switch
        {
            ShipmentQuote quote => await BookAsync(command, quote.Total, cancellationToken),
            RuleViolation violation => violation,
        };

    private async Task<Shipment> BookAsync(
        BookShipmentCommand command,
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
                PaymentAuthorized => ScheduleAsync(
                    shipment,
                    command.PickupSlotId,
                    cancellationToken
                ),
                RuleViolation refusal => RejectAsync(shipment, refusal, cancellationToken),
            }
        );
        return shipment;
    }

    private async Task ScheduleAsync(
        Shipment shipment,
        PickupSlotId pickupSlotId,
        CancellationToken cancellationToken
    )
    {
        var scheduling = await ScheduleOrReleasePaymentAsync(
            shipment,
            pickupSlotId,
            cancellationToken
        );
        await (
            scheduling switch
            {
                PickupScheduled => ConfirmOrReleaseAsync(shipment, cancellationToken),
                RuleViolation refusal => CompensateAsync(shipment, refusal, cancellationToken),
            }
        );
    }

    /// <summary>
    /// Billing has already saved the authorised payment. If the pickup cannot be requested, the
    /// authorisation is voided before the failure propagates.
    /// </summary>
    private async Task<Result<PickupScheduled>> ScheduleOrReleasePaymentAsync(
        Shipment shipment,
        PickupSlotId pickupSlotId,
        CancellationToken cancellationToken
    )
    {
        try
        {
            return await delivery.ScheduleAsync(
                new SchedulePickup(shipment.Id, shipment.TrackingNumber, pickupSlotId),
                cancellationToken
            );
        }
        catch
        {
            await ReleasePaymentAsync(shipment);
            throw;
        }
    }

    /// <summary>
    /// Billing and Delivery have already saved the payment and the pickup. If the confirmed shipment
    /// cannot be saved, both are released before the failure propagates.
    /// </summary>
    private async Task ConfirmOrReleaseAsync(Shipment shipment, CancellationToken cancellationToken)
    {
        try
        {
            shipment.Confirm(timeProvider.GetUtcNow());
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await ReleasePickupAsync(shipment);
            await ReleasePaymentAsync(shipment);
            throw;
        }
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
    /// Releasing a pickup goes ahead even when the request was cancelled: a pickup left reserved takes
    /// the capacity of another booking. Delivery's answer is not needed, since the job is still
    /// awaiting pickup.
    /// </summary>
    private async Task ReleasePickupAsync(Shipment shipment) =>
        await delivery.CancelAsync(new CancelPickup(shipment.Id), CancellationToken.None);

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
