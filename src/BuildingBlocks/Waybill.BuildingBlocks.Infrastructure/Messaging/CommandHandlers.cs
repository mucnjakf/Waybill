using Wolverine;

namespace Waybill.BuildingBlocks.Infrastructure.Messaging;

public static class CommandHandlers
{
    /// <summary>
    /// How many messages of one type are handled at the same time, whatever the machine. Most of the
    /// time they wait for the payment provider or the database.
    /// </summary>
    internal const int ParallelMessagesPerQueue = 20;

    extension(WolverineOptions options)
    {
        /// <summary>
        /// Registers a handler, or a saga, of messages that are sent rather than invoked: nobody waits
        /// for the answer, so a failure is retried (<see cref="CommandRetryPolicy"/>). Each message
        /// type has its own durable queue: a local one, or one of the broker if it comes from another
        /// service (<see cref="ServiceQueues"/>). The handler must tolerate a repeated message.
        /// </summary>
        public void AddCommandHandler<THandler>()
        {
            options.Discovery.IncludeType<THandler>();
            options.Policies.Add(new CommandRetryPolicy(typeof(THandler)));
        }
    }
}
