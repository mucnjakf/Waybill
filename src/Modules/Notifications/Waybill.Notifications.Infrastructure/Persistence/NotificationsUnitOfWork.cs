using Waybill.BuildingBlocks.Infrastructure.Persistence;
using Waybill.Notifications.Application;
using Wolverine;

namespace Waybill.Notifications.Infrastructure.Persistence;

internal sealed class NotificationsUnitOfWork(
    NotificationsDbContext dbContext,
    IMessageContext messageContext
) : InboxUnitOfWork<NotificationsDbContext>(dbContext, messageContext), INotificationsUnitOfWork;
