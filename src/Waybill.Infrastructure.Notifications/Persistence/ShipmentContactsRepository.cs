using Microsoft.EntityFrameworkCore;
using Waybill.Application.Notifications;
using Waybill.Domain.Common;
using Waybill.Domain.Notifications;

namespace Waybill.Infrastructure.Notifications.Persistence;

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
