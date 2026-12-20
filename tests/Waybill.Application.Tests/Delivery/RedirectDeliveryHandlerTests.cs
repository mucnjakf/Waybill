using Waybill.Application.Tests.Support;
using Waybill.Delivery.Application;
using Waybill.Delivery.Contracts;
using Waybill.Delivery.Domain;
using Waybill.SharedKernel;

namespace Waybill.Application.Tests.Delivery;

/// <summary>What redirecting does is covered by the use case that asks for it, <c>RedirectShipment</c>.</summary>
public sealed class RedirectDeliveryHandlerTests
{
    private readonly Scenario _scenario = new();

    [Fact]
    public async Task A_request_whose_sender_has_stopped_waiting_changes_nothing()
    {
        var shipment = await _scenario.ConfirmedShipmentAsync();
        var request = new RedirectDelivery(
            shipment.Id,
            PostalCode.From("31000"),
            ValidUntil: TestData.Now
        );
        _scenario.Clock.Advance(TimeSpan.FromMilliseconds(1));

        var answer = await _scenario
            .RedirectDeliveryHandler()
            .HandleAsync(request, CancellationToken.None);

        answer
            .Should()
            .Be(new DeliveryRedirection(shipment.Id, RedirectDeliveryHandler.TooLateReason));
        _scenario
            .DeliveryJobs.All.Single()
            .DeliveryArea.Should()
            .Be(DeliveryArea.For(TestData.Recipient.Address.PostalCode));
        _scenario.DeliveryUnitOfWork.Saves.Should().Be(0);
    }
}
