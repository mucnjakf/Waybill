using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Waybill.Delivery.Api;
using Waybill.Delivery.Application;
using Waybill.Delivery.Contracts;
using Waybill.Delivery.Domain;
using Waybill.SharedKernel;

namespace Waybill.Services.Tests.Delivery;

/// <summary>
/// The service on its own: it is asked about a slot over HTTP and for a pickup over the broker, as
/// Shipments asks, and its clients use the public API.
/// </summary>
public sealed class DeliveryServiceTests(DeliveryServiceFactory service)
{
    private const string PostalCode = "10000";

    private const string Courier = "C11-1";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly HttpClient _client = service.CreateClient();

    private readonly ShipmentId _shipmentId = NewShipment();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_slots_of_the_area_serving_a_postal_code_are_listed_in_order()
    {
        var slots = await SlotsAsync(DeliveryServiceFactory.FirstDate);

        slots.Select(s => s.WindowStart).Should().Equal(PickupSlot.WindowStarts);
        slots.Should().OnlyContain(s => s.Area == 11 && s.Date == DeliveryServiceFactory.FirstDate);
    }

    [Fact]
    public async Task Another_service_learns_that_a_slot_can_be_booked()
    {
        using var response = await CheckAsync(await FreeSlotAsync(), PostalCode);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Another_service_learns_why_a_slot_cannot_be_booked()
    {
        using var unknown = await CheckAsync(Guid.NewGuid(), PostalCode);
        using var otherArea = await CheckAsync(await FreeSlotAsync(), "21000");

        (await RefusalAsync(unknown)).Should().Contain("does not exist");
        (await RefusalAsync(otherArea)).Should().Contain("does not serve postal code 21000");
    }

    [Theory]
    [InlineData("/api/delivery/pickup-slots?postalCode=abc&date=2027-01-04")]
    [InlineData("/internal/pickup-slots/019b8000-0000-7000-8000-000000000000?postalCode=abc")]
    public async Task A_malformed_postal_code_is_400(string path)
    {
        using var response = await _client.GetAsync(path, Cancellation);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task A_full_slot_is_answered_with_a_refusal()
    {
        var slot = (await SlotsAsync(DeliveryServiceFactory.SecondDate))[0].Id;
        foreach (var _ in Enumerable.Range(0, DeliveryServiceFactory.SlotCapacity))
        {
            await ScheduleAsync(NewShipment(), slot);
        }

        await RequestPickupAsync(_shipmentId, slot);

        var answer = await service.AnswerAsync<PickupRefused>(_shipmentId);
        answer.GetProperty("reason").GetString().Should().Be("The pickup slot is fully booked.");
    }

    [Fact]
    public async Task A_scheduled_shipment_goes_from_pickup_through_a_failed_attempt_to_delivery()
    {
        await ScheduleAsync(_shipmentId, await FreeSlotAsync());

        using var early = await PostAttemptAsync(AttemptResult.Delivered, "Ivo Ivić", null);
        using var pickup = await PostPickupAsync(_shipmentId, Courier);
        using var failed = await PostAttemptAsync(AttemptResult.Failed, null, "Nobody at home");
        using var delivered = await PostAttemptAsync(AttemptResult.Delivered, "Ivo Ivić", null);

        early.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ReadAsync<DeliveryJobResponse>(pickup)).PickedUpBy.Should().Be(Courier);
        failed.StatusCode.Should().Be(HttpStatusCode.OK);
        var job = await ReadAsync<DeliveryJobResponse>(delivered);
        job.Status.Should().Be(DeliveryStatus.Delivered);
        job.Attempts.Select(a => a.Successful).Should().Equal(false, true);
    }

    [Fact]
    public async Task A_shipment_to_a_locker_is_collected_with_its_code()
    {
        await RequestPickupAsync(_shipmentId, await FreeSlotAsync(), LockerId.From("L02-1"));
        await service.AnswerAsync<PickupScheduled>(_shipmentId);
        using var pickup = await PostPickupAsync(_shipmentId, Courier);

        using var placed = await PostAttemptAsync(AttemptResult.PlacedInLocker, null, null);
        var code = await PickupCodeAsync();
        using var malformed = await CollectAsync("12345");
        using var wrong = await CollectAsync(code == "000000" ? "000001" : "000000");
        using var collected = await CollectAsync(code);

        (await placed.Content.ReadAsStringAsync(Cancellation))
            .Should()
            .NotContain(code, "only the recipient may learn it");
        (await ReadAsync<DeliveryJobResponse>(placed)).Status.Should().Be(DeliveryStatus.InLocker);
        malformed.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        wrong.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ReadAsync<DeliveryJobResponse>(collected))
            .Status.Should()
            .Be(DeliveryStatus.Delivered);
    }

    [Fact]
    public async Task A_collection_for_an_unknown_shipment_is_404()
    {
        using var response = await CollectAsync("123456");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task A_scheduled_pickup_is_cancelled_on_request_and_again_when_asked_again()
    {
        await ScheduleAsync(_shipmentId, await FreeSlotAsync());
        var cancelled = new PickupCancellation(_shipmentId, RefusalReason: null);

        (await CancelAsync()).Should().Be(cancelled);
        (await CancelAsync()).Should().Be(cancelled);

        using var pickup = await PostPickupAsync(_shipmentId, Courier);
        pickup.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Parcels_that_are_picked_up_can_no_longer_be_cancelled()
    {
        await ScheduleAsync(_shipmentId, await FreeSlotAsync());
        using var pickup = await PostPickupAsync(_shipmentId, Courier);

        var answer = await CancelAsync();

        pickup.StatusCode.Should().Be(HttpStatusCode.OK);
        answer.ShipmentId.Should().Be(_shipmentId);
        answer.RefusalReason.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task A_delivered_attempt_needs_a_receiver()
    {
        using var response = await PostAttemptAsync(AttemptResult.Delivered, null, null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task A_pickup_with_an_invalid_courier_is_400_and_for_an_unknown_shipment_404()
    {
        using var invalid = await PostPickupAsync(_shipmentId, "courier-1");
        using var unknown = await PostPickupAsync(_shipmentId, Courier);

        invalid.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        unknown.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task The_document_describes_the_operations_of_the_service()
    {
        using var document = JsonDocument.Parse(
            await _client.GetStringAsync("/openapi/v1.json", Cancellation)
        );

        document
            .RootElement.GetProperty("paths")
            .EnumerateObject()
            .SelectMany(path => path.Value.EnumerateObject())
            .Select(operation => operation.Value.GetProperty("operationId").GetString())
            .Should()
            .BeEquivalentTo(
                "ListPickupSlots",
                "ConfirmPickup",
                "RecordDeliveryAttempt",
                "CollectParcels",
                "CheckPickupSlot"
            );
    }

    private static ShipmentId NewShipment() =>
        ShipmentId.New(new DateTimeOffset(2027, 1, 4, 9, 0, 0, TimeSpan.Zero));

    private async Task<List<PickupSlotResponse>> SlotsAsync(DateOnly date) =>
        (
            await _client.GetFromJsonAsync<List<PickupSlotResponse>>(
                $"/api/delivery/pickup-slots?postalCode={PostalCode}&date={date:yyyy-MM-dd}",
                Json,
                Cancellation
            )
        )!;

    private async Task<Guid> FreeSlotAsync() =>
        (await SlotsAsync(DeliveryServiceFactory.FirstDate))[0].Id;

    private Task<HttpResponseMessage> CheckAsync(Guid slot, string postalCode) =>
        _client.GetAsync($"/internal/pickup-slots/{slot}?postalCode={postalCode}", Cancellation);

    private static async Task<string?> RefusalAsync(HttpResponseMessage response)
    {
        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        return (await ReadAsync<ProblemDetails>(response)).Detail;
    }

    private async Task ScheduleAsync(ShipmentId shipmentId, Guid slot)
    {
        await RequestPickupAsync(shipmentId, slot);
        await service.AnswerAsync<PickupScheduled>(shipmentId);
    }

    private Task RequestPickupAsync(ShipmentId shipmentId, Guid slot, LockerId? lockerId = null) =>
        service.SendAsync(
            new SchedulePickup(shipmentId, TrackingNumber.New(), PickupSlotId.From(slot), lockerId)
        );

    private Task<PickupCancellation> CancelAsync() =>
        service.AskAsync<CancelPickup, PickupCancellation>(
            new CancelPickup(_shipmentId, DateTimeOffset.UtcNow.AddMinutes(1))
        );

    private Task<HttpResponseMessage> PostPickupAsync(ShipmentId shipmentId, string courier) =>
        _client.PostAsJsonAsync(
            $"/api/delivery/shipments/{shipmentId}/pickup",
            new ConfirmPickupRequest(courier),
            Json,
            Cancellation
        );

    private Task<HttpResponseMessage> PostAttemptAsync(
        AttemptResult result,
        string? receivedBy,
        string? failureReason
    ) =>
        _client.PostAsJsonAsync(
            $"/api/delivery/shipments/{_shipmentId}/attempts",
            new RecordAttemptRequest(result, receivedBy, failureReason),
            Json,
            Cancellation
        );

    private Task<HttpResponseMessage> CollectAsync(string pickupCode) =>
        _client.PostAsJsonAsync(
            $"/api/delivery/shipments/{_shipmentId}/collection",
            new CollectParcelsRequest(pickupCode),
            Json,
            Cancellation
        );

    /// <summary>The code as stored; it leaves the service only in the event for Notifications.</summary>
    private async Task<string> PickupCodeAsync()
    {
        await using var scope = service.Services.CreateAsyncScope();
        var deliveryJob = await scope
            .ServiceProvider.GetRequiredService<IDeliveryJobRepository>()
            .FindByShipmentAsync(_shipmentId, Cancellation);
        return deliveryJob!.PickupCode!.Value;
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(Json, Cancellation))!;
}
