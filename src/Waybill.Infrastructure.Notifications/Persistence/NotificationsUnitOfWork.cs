using Waybill.Application.Notifications;
using Wolverine;
using Wolverine.EntityFrameworkCore.Internals;
using Wolverine.Runtime;

namespace Waybill.Infrastructure.Notifications.Persistence;

/// <summary>
/// Saves what an integration event changed, and marks the event as handled in the same transaction.
/// Events are delivered at least once; after a crash only the events that are not marked are delivered
/// again, so a saved change is never repeated. The save must be the last thing the handler does.
/// </summary>
internal sealed class NotificationsUnitOfWork(
    NotificationsDbContext dbContext,
    IMessageContext messageContext
) : INotificationsUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        // The transaction holds one save, so a savepoint before it would only cost a round trip.
        dbContext.Database.AutoSavepointsEnabled = false;
        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            cancellationToken
        );
        await dbContext.SaveChangesAsync(cancellationToken);
        await new EfCoreEnvelopeTransaction(
            dbContext,
            (MessageContext)messageContext,
            []
        ).CommitAsync(cancellationToken, flushOutgoingMessages: false);
    }
}
