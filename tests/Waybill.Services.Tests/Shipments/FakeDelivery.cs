using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Waybill.BuildingBlocks.Application;
using Waybill.Delivery.Contracts;
using Waybill.SharedKernel;
using Waybill.Shipments.Application;

namespace Waybill.Services.Tests.Shipments;

/// <summary>
/// The Delivery service as Shipments sees it. It schedules, redirects and cancels every pickup, except
/// those in a few slots, so a test can provoke each failure by the slot it books.
/// </summary>
internal sealed class FakeDelivery(IConfiguration configuration, IServiceScopeFactory scopes)
    : FakeService<SchedulePickup>(configuration, scopes),
        IDelivery
{
    public static readonly Guid FreeSlot = Guid.CreateVersion7();

    public static readonly Guid FullSlot = Guid.CreateVersion7();

    public static readonly Guid UnknownSlot = Guid.CreateVersion7();

    /// <summary>The check of this slot is not answered.</summary>
    public static readonly Guid UnansweredSlot = Guid.CreateVersion7();

    /// <summary>Pickups in this slot have started, so they cannot be redirected or cancelled.</summary>
    public static readonly Guid StartedSlot = Guid.CreateVersion7();

    /// <summary>The redirect or cancellation of a pickup in this slot is not answered.</summary>
    public static readonly Guid SilentSlot = Guid.CreateVersion7();

    private readonly ConcurrentDictionary<ShipmentId, Guid> _scheduled = new();

    public Task<Result<PickupSlotId>> FindSlotAsync(
        PickupSlotId id,
        PostalCode pickupPostalCode,
        CancellationToken cancellationToken
    ) =>
        id.Value == UnansweredSlot ? throw Unavailable()
        : id.Value == UnknownSlot
            ? Task.FromResult<Result<PickupSlotId>>(new RuleViolation("The slot does not exist."))
        : Task.FromResult<Result<PickupSlotId>>(id);

    public Task<Result<ShipmentId>> RedirectAsync(
        ShipmentId shipmentId,
        PostalCode deliveryPostalCode,
        CancellationToken cancellationToken
    ) => ChangeAsync(shipmentId);

    public Task<Result<ShipmentId>> CancelPickupAsync(
        ShipmentId shipmentId,
        CancellationToken cancellationToken
    ) => ChangeAsync(shipmentId);

    private Task<Result<ShipmentId>> ChangeAsync(ShipmentId shipmentId) =>
        _scheduled[shipmentId] == SilentSlot ? throw Unavailable()
        : _scheduled[shipmentId] == StartedSlot
            ? Task.FromResult<Result<ShipmentId>>(new RuleViolation("The parcels are picked up."))
        : Task.FromResult<Result<ShipmentId>>(shipmentId);

    protected override Task DecideAsync(ShipmentId shipmentId, JsonElement request)
    {
        var slot = request.GetProperty("pickupSlotId").GetGuid();
        _scheduled[shipmentId] = slot;
        return slot == FullSlot
            ? AnswerAsync(new PickupRefused(shipmentId, "The slot is full."))
            : AnswerAsync(new PickupScheduled(shipmentId));
    }

    private static ServiceUnavailableException Unavailable() =>
        new("Delivery", new TimeoutException());
}
