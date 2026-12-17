using System.Net;
using Waybill.AcceptanceTests.Contract;

namespace Waybill.AcceptanceTests.Support;

/// <summary>The steps that many tests share, each one going through the public API.</summary>
public static class Scenario
{
    extension(WaybillClient client)
    {
        public async Task<PickupSlot> FirstSlotAsync(string postalCode) =>
            (
                await client.GetAsync<List<PickupSlot>>(
                    Paths.PickupSlots(postalCode, TestData.FirstPickupDate)
                )
            )[0];

        public async Task<PickupSlot> SlotAsync(Guid id, string postalCode) =>
            (
                await client.GetAsync<List<PickupSlot>>(
                    Paths.PickupSlots(postalCode, TestData.FirstPickupDate)
                )
            ).Single(slot => slot.Id == id);

        /// <summary>Books and waits until the booking saga has finished, either way.</summary>
        public async Task<Shipment> BookAsync(BookShipmentRequest request)
        {
            Guid id;
            using (var response = await client.PostAsync(Paths.Shipments, request))
            {
                response.StatusCode.Should().Be(HttpStatusCode.Accepted);
                id = (await WaybillClient.ReadAsync<Shipment>(response)).Id;
            }

            return await client.EventuallyAsync<Shipment>(Paths.Shipment(id), shipment =>
                shipment.Status is ShipmentStatus.Confirmed or ShipmentStatus.Rejected
            );
        }

        /// <summary>Books a small domestic shipment from the default sender and expects it confirmed.</summary>
        public async Task<Shipment> BookConfirmedAsync()
        {
            var slot = await client.FirstSlotAsync(TestData.SenderPostalCode);
            var shipment = await client.BookAsync(TestData.Booking(slot.Id));
            shipment.Status.Should().Be(ShipmentStatus.Confirmed);
            return shipment;
        }

        public async Task<Shipment> PickUpAsync(Shipment shipment)
        {
            using (
                var response = await client.PostAsync(
                    Paths.Pickup(shipment.Id),
                    new ConfirmPickupRequest(TestData.Courier)
                )
            )
            {
                response.StatusCode.Should().Be(HttpStatusCode.OK);
            }

            return await client.EventuallyAsync<Shipment>(Paths.Shipment(shipment.Id), s =>
                s.Status == ShipmentStatus.PickedUp
            );
        }
    }
}
