using Microsoft.EntityFrameworkCore;
using Waybill.Notifications.Application;
using Waybill.Notifications.Domain;
using Waybill.SharedKernel;

namespace Waybill.Notifications.Infrastructure.Persistence;

internal sealed class ShipmentContactsRepository(NotificationsDbContext dbContext)
    : IShipmentContactsRepository
{
    public Task<ShipmentContacts?> FindAsync(
        ShipmentId shipmentId,
        CancellationToken cancellationToken
    ) =>
        dbContext.ShipmentContacts.SingleOrDefaultAsync(
            c => c.ShipmentId == shipmentId,
            cancellationToken
        );

    public void Add(ShipmentContacts contacts) => dbContext.ShipmentContacts.Add(contacts);
}
