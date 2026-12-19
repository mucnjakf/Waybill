using Waybill.Application.Notifications;
using Waybill.Domain.Common;
using Waybill.Domain.Notifications;

namespace Waybill.Application.Tests.Fakes;

internal sealed class InMemoryShipmentContacts : IShipmentContactsRepository
{
    private readonly List<ShipmentContacts> _contacts = [];

    public IReadOnlyList<ShipmentContacts> All => _contacts;

    public Task<ShipmentContacts?> FindAsync(
        ShipmentId shipmentId,
        CancellationToken cancellationToken
    ) => Task.FromResult(_contacts.SingleOrDefault(c => c.ShipmentId == shipmentId));

    public void Add(ShipmentContacts contacts) => _contacts.Add(contacts);
}
