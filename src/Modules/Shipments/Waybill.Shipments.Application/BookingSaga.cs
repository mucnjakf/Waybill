using Waybill.Billing.Contracts;
using Waybill.Delivery.Contracts;
using Waybill.SharedKernel;
using Wolverine;
using Wolverine.Persistence.Sagas;

namespace Waybill.Shipments.Application;

/// <summary>
/// The booking of one pending shipment, as a process that outlives the request:
/// <list type="number">
/// <item>Billing authorises the payment; a refusal rejects the shipment;</item>
/// <item>Delivery reserves the pickup; a full slot voids the payment and rejects the shipment;</item>
/// <item>the shipment is confirmed.</item>
/// </list>
/// Each method takes one answer and returns the next messages. The saga and the messages it returns
/// are saved in one transaction, so a booking interrupted by a crash goes on from its last step.
/// </summary>
/// <remarks>
/// Messages are delivered at least once and every step may be repeated. An answer that arrives after
/// the saga has ended is a repeated one, and is dropped.
/// </remarks>
[SagaMissing(SagaMissingBehavior.Discard)]
public sealed class BookingSaga : Saga
{
    /// <summary>The shipment being booked.</summary>
    public required ShipmentId Id { get; init; }

    public required TrackingNumber TrackingNumber { get; init; }

    public required PickupSlotId PickupSlotId { get; init; }

    /// <summary>Unknown for a booking that started before it was passed on to Delivery.</summary>
    public PostalCode? DeliveryPostalCode { get; init; }

    public static (BookingSaga, AuthorizePayment) Start(StartBooking command) =>
        (
            new BookingSaga
            {
                Id = command.ShipmentId,
                TrackingNumber = command.TrackingNumber,
                PickupSlotId = command.PickupSlotId,
                DeliveryPostalCode = command.DeliveryPostalCode,
            },
            new AuthorizePayment(command.ShipmentId, command.Price)
        );

    public SchedulePickup Handle(
        [SagaIdentityFrom(nameof(PaymentAuthorized.ShipmentId))] PaymentAuthorized _
    ) => new(Id, TrackingNumber, PickupSlotId, DeliveryPostalCode);

    public RejectShipment Handle(
        [SagaIdentityFrom(nameof(PaymentRefused.ShipmentId))] PaymentRefused refusal
    )
    {
        MarkCompleted();
        return new RejectShipment(Id, refusal.Reason);
    }

    public ConfirmShipment Handle(
        [SagaIdentityFrom(nameof(PickupScheduled.ShipmentId))] PickupScheduled _
    )
    {
        MarkCompleted();
        return new ConfirmShipment(Id);
    }

    public (VoidPayment, RejectShipment) Handle(
        [SagaIdentityFrom(nameof(PickupRefused.ShipmentId))] PickupRefused refusal
    )
    {
        MarkCompleted();
        return (new VoidPayment(Id), new RejectShipment(Id, refusal.Reason));
    }
}
