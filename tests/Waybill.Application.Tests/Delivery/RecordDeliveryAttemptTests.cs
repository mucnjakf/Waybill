using Waybill.Application.Tests.Support;
using Waybill.Delivery.Application;
using Waybill.Delivery.Domain;
using Waybill.Delivery.Domain.Events;
using Waybill.SharedKernel;

namespace Waybill.Application.Tests.Delivery;

public sealed class RecordDeliveryAttemptTests
{
    private readonly Scenario _scenario = new();

    [Fact]
    public async Task A_successful_attempt_delivers_the_parcels()
    {
        var shipmentId = await PickedUpShipmentAsync();

        var deliveryJob = (
            await RecordAsync(shipmentId, new SuccessfulAttempt("Ivo Ivić"))
        ).ShouldSucceed();

        deliveryJob.Status.Should().Be(DeliveryStatus.Delivered);
        deliveryJob
            .DomainEvents.Should()
            .ContainSingle()
            .Which.Should()
            .BeOfType<ParcelDelivered>();
        _scenario
            .DeliveryUnitOfWork.Saves.Should()
            .Be(2, "one for the pickup, one for the delivery");
    }

    [Fact]
    public async Task A_failed_attempt_is_recorded_with_its_reason()
    {
        var shipmentId = await PickedUpShipmentAsync();

        var deliveryJob = (
            await RecordAsync(shipmentId, new FailedAttempt("Nobody at home"))
        ).ShouldSucceed();

        deliveryJob.Status.Should().Be(DeliveryStatus.PickedUp);
        deliveryJob
            .Attempts.Should()
            .ContainSingle()
            .Which.FailureReason.Should()
            .Be("Nobody at home");
        deliveryJob
            .DomainEvents.Should()
            .ContainSingle()
            .Which.Should()
            .BeOfType<DeliveryAttemptFailed>();
    }

    [Fact]
    public async Task An_attempt_before_pickup_is_refused_and_not_saved()
    {
        var shipment = await _scenario.ConfirmedShipmentAsync();

        (await RecordAsync(shipment.Id, new SuccessfulAttempt("Ivo Ivić"))).ShouldBeRefused();

        _scenario.DeliveryUnitOfWork.Saves.Should().Be(0);
    }

    [Fact]
    public async Task A_shipment_without_a_delivery_job_is_not_found() =>
        (
            await RecordAsync(ShipmentId.New(TestData.Now), new FailedAttempt("Nobody at home"))
        ).ShouldBeNotFound();

    private async Task<ShipmentId> PickedUpShipmentAsync()
    {
        var shipment = await _scenario.ConfirmedShipmentAsync();
        var deliveryJob = (
            await _scenario
                .ConfirmPickup()
                .ExecuteAsync(
                    new ConfirmPickupCommand(shipment.Id, CourierId.From("C11-1")),
                    CancellationToken.None
                )
        ).ShouldSucceed();
        deliveryJob.ClearDomainEvents();
        return shipment.Id;
    }

    private Task<CommandResult<DeliveryJob>> RecordAsync(
        ShipmentId shipmentId,
        AttemptOutcome outcome
    ) =>
        _scenario
            .RecordDeliveryAttempt()
            .ExecuteAsync(
                new RecordDeliveryAttemptCommand(shipmentId, outcome),
                CancellationToken.None
            );
}
