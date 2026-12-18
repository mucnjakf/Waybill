using Waybill.Application.Shipments;
using Waybill.Domain.Shipments;
using Waybill.SharedKernel;

namespace Waybill.Application.Tests.Fakes;

internal sealed class InMemoryShipments : IShipmentRepository
{
    private readonly Dictionary<ShipmentId, Shipment> _shipments = [];

    public IReadOnlyCollection<Shipment> All => _shipments.Values;

    public Task<Shipment?> FindAsync(ShipmentId id, CancellationToken cancellationToken) =>
        Task.FromResult(_shipments.GetValueOrDefault(id));

    public void Add(Shipment shipment) => _shipments.Add(shipment.Id, shipment);
}
