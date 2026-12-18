using Waybill.Application.Tests.Support;
using Waybill.SharedKernel;
using Waybill.Shipments.Application;
using Waybill.Shipments.Domain;
using Waybill.Shipments.Domain.Events;

namespace Waybill.Application.Tests.Shipments;

public sealed class BookingOutcomeHandlerTests
{
    private readonly Scenario _scenario = new();

    [Fact]
    public async Task A_pending_shipment_is_confirmed()
    {
        var shipment = await PendingShipmentAsync();

        await ConfirmAsync(shipment.Id);

        shipment.Status.Should().Be(ShipmentStatus.Confirmed);
        shipment.ConfirmedAt.Should().Be(TestData.Now);
        shipment.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<ShipmentConfirmed>();
        _scenario.ShipmentsUnitOfWork.Saves.Should().Be(1);
    }

    [Fact]
    public async Task A_pending_shipment_is_rejected_with_the_reason()
    {
        var shipment = await PendingShipmentAsync();

        await RejectAsync(shipment.Id);

        shipment.Status.Should().Be(ShipmentStatus.Rejected);
        shipment.RejectionReason.Should().Be("Card expired");
        shipment.RejectedAt.Should().Be(TestData.Now);
        _scenario.ShipmentsUnitOfWork.Saves.Should().Be(1);
    }

    [Fact]
    public async Task A_repeated_confirmation_publishes_nothing_more()
    {
        var shipment = await _scenario.ConfirmedShipmentAsync();

        await ConfirmAsync(shipment.Id);

        shipment.DomainEvents.Should().BeEmpty();
        _scenario.ShipmentsUnitOfWork.Saves.Should().Be(0);
    }

    [Fact]
    public async Task A_shipment_with_an_outcome_is_not_rejected()
    {
        var shipment = await _scenario.ConfirmedShipmentAsync();

        await RejectAsync(shipment.Id);

        shipment.Status.Should().Be(ShipmentStatus.Confirmed);
        _scenario.ShipmentsUnitOfWork.Saves.Should().Be(0);
    }

    [Fact]
    public async Task An_unknown_shipment_fails()
    {
        var act = () => ConfirmAsync(ShipmentId.New(TestData.Now));

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*does not exist*");
    }

    private Task ConfirmAsync(ShipmentId shipmentId) =>
        _scenario
            .BookingOutcomeHandler()
            .HandleAsync(new ConfirmShipment(shipmentId), CancellationToken.None);

    private Task RejectAsync(ShipmentId shipmentId) =>
        _scenario
            .BookingOutcomeHandler()
            .HandleAsync(new RejectShipment(shipmentId, "Card expired"), CancellationToken.None);

    private async Task<Shipment> PendingShipmentAsync()
    {
        var shipment = (
            await _scenario
                .BookShipment()
                .ExecuteAsync(Scenario.BookingIn(_scenario.OpenSlot()), CancellationToken.None)
        ).ShouldSucceed();
        _scenario.ShipmentsUnitOfWork.Forget();
        return shipment;
    }
}
