using Microsoft.EntityFrameworkCore;
using Wolverine;
using Wolverine.EntityFrameworkCore.Internals;
using Wolverine.Runtime;

namespace Waybill.BuildingBlocks.Infrastructure.Persistence;

/// <summary>
/// Saves what a consumer changed because of an integration event, and marks the event as handled in
/// the same transaction. Events are delivered at least once; after a crash only the events that are not
/// marked are delivered again, so a saved change is never repeated.
/// </summary>
/// <remarks>
/// The save must be the last thing the handler does: what it does afterwards is lost in a crash. A
/// command handler that answers after saving must not use it, and has to tolerate a repeated command.
/// </remarks>
public class InboxUnitOfWork<TContext>(TContext dbContext, IMessageContext messageContext)
    where TContext : DbContext
{
    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        if (messageContext.Envelope is null)
        {
            // Not called by a message handler.
            await dbContext.SaveChangesAsync(cancellationToken);
            return;
        }

        // The transaction holds one save, so a savepoint before it would only cost a round trip.
        dbContext.Database.AutoSavepointsEnabled = false;
        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            cancellationToken
        );
        await dbContext.SaveChangesAsync(cancellationToken);
        // The commit the generated saga handlers use: it marks the message, then commits.
        await new EfCoreEnvelopeTransaction(
            dbContext,
            (MessageContext)messageContext,
            []
        ).CommitAsync(cancellationToken, flushOutgoingMessages: false);
    }
}
