using Waybill.Delivery.Contracts;
using Waybill.Pricing.Contracts;
using Waybill.SharedKernel;
using Waybill.Shipments.Domain;

namespace Waybill.Shipments.Application;

/// <summary>
/// O3: accepts a booking. Delivery checks that the pickup slot exists and serves the sender's
/// address, Pricing quotes the shipment, and the shipment is saved as pending together with the start
/// of its <see cref="BookingSaga"/>, which reserves the payment and the pickup and then confirms or
/// rejects the shipment.
/// </summary>
public sealed class BookShipment(
    IPricing pricing,
    IDelivery delivery,
    IShipmentRepository shipments,
    IBookingProcess bookingProcess,
    IShipmentsUnitOfWork unitOfWork,
    TimeProvider timeProvider
)
{
    /// <returns>
    /// The pending shipment, or a <see cref="RuleViolation"/> if the request cannot be booked at all;
    /// nothing is saved in that case.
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
            ShipmentQuote quote => await AcceptAsync(command, quote.Total, cancellationToken),
            RuleViolation violation => violation,
        };

    private async Task<Shipment> AcceptAsync(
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
            timeProvider.GetUtcNow(),
            command.LockerId
        );
        shipments.Add(shipment);
        await bookingProcess.StartAsync(
            new StartBooking(
                shipment.Id,
                shipment.TrackingNumber,
                command.PickupSlotId,
                price,
                command.LockerId
            )
        );
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return shipment;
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
            ],
            ToLocker: command.LockerId is not null
        );
}
