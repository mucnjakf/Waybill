using Waybill.Application.Delivery;
using Waybill.Domain.Common;
using Waybill.Domain.Delivery;

namespace Waybill.Application.Tests.Fakes;

internal sealed class InMemoryDeliveryJobs : IDeliveryJobRepository
{
    private readonly List<DeliveryJob> _deliveryJobs = [];

    public IReadOnlyList<DeliveryJob> All => _deliveryJobs;

    public Task<DeliveryJob?> FindByShipmentAsync(
        ShipmentId shipmentId,
        CancellationToken cancellationToken
    ) => Task.FromResult(_deliveryJobs.SingleOrDefault(j => j.ShipmentId == shipmentId));

    public void Add(DeliveryJob deliveryJob) => _deliveryJobs.Add(deliveryJob);
}
