using Waybill.Application.Tests.Support;
using Waybill.Delivery.Application;
using Waybill.Delivery.Contracts;
using Waybill.Delivery.Domain;

namespace Waybill.Application.Tests.Delivery;

/// <summary>What cancelling does is covered by the use case that asks for it, <c>CancelShipment</c>.</summary>
public sealed class CancelPickupHandlerTests
{
    private readonly Scenario _scenario = new();

    [Fact]
    public async Task A_request_whose_sender_has_stopped_waiting_changes_nothing()
    {
        var shipment = await _scenario.ConfirmedShipmentAsync();
        var request = new CancelPickup(shipment.Id, ValidUntil: TestData.Now);
        _scenario.Clock.Advance(TimeSpan.FromMilliseconds(1));

        var answer = await _scenario
            .CancelPickupHandler()
            .HandleAsync(request, CancellationToken.None);

        answer.Should().Be(new PickupCancellation(shipment.Id, CancelPickupHandler.TooLateReason));
        _scenario.DeliveryJobs.All.Single().Status.Should().Be(DeliveryStatus.AwaitingPickup);
        _scenario.DeliveryUnitOfWork.Commits.Should().Be(0);
    }
}
