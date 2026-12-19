using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Waybill.Api.Tests.Support;
using Waybill.SharedKernel;
using Waybill.Shipments.Api;
using Waybill.Shipments.Domain;
using Waybill.Shipments.Infrastructure.Persistence;

namespace Waybill.Api.Tests;

/// <summary>The API with a broker of its own, which can crash without disturbing other tests.</summary>
public sealed class BrokerOutageTests : IAsyncLifetime
{
    private readonly ApiFactory _factory = new();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public ValueTask InitializeAsync() => _factory.InitializeAsync();

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    /// <summary>
    /// The first booking's payment request is written to the connection, but the broker dies without
    /// having read it. The second is booked while there is no broker.
    /// </summary>
    [Fact]
    public async Task Bookings_made_while_the_broker_fails_are_confirmed_once_it_is_back()
    {
        var client = new ApiClient(_factory.CreateClient());
        await client.BookAsync(TestData.Booking(FakeDelivery.FreeSlot));

        await _factory.FreezeBrokerAsync();
        var unread = await BookAsync(client);
        await PaymentRequestedAsync(unread.Id);
        await _factory.CrashBrokerAsync();
        var unsent = await BookAsync(client);

        foreach (var shipment in new[] { unread, unsent })
        {
            await client.EventuallyAsync<ShipmentResponse>($"/api/shipments/{shipment.Id}", s =>
                s.Status == ShipmentStatus.Confirmed
            );
        }
    }

    private static async Task<ShipmentResponse> BookAsync(ApiClient client)
    {
        using var response = await client.PostAsync(
            "/api/shipments",
            TestData.Booking(FakeDelivery.FreeSlot)
        );
        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        return await ApiClient.ReadAsync<ShipmentResponse>(response);
    }

    /// <summary>
    /// The request is sent as soon as the saga is saved. Nothing shows from outside that this has
    /// happened, hence the pause.
    /// </summary>
    private async Task PaymentRequestedAsync(Guid shipmentId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var sagas = scope.ServiceProvider.GetRequiredService<ShipmentsDbContext>().BookingSagas;
        while (!await sagas.AnyAsync(saga => saga.Id == ShipmentId.From(shipmentId), Cancellation))
        {
            await Task.Delay(TimeSpan.FromMilliseconds(50), Cancellation);
        }

        await Task.Delay(TimeSpan.FromSeconds(1), Cancellation);
    }
}
