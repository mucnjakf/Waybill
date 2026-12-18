using Wolverine;

namespace Waybill.BuildingBlocks.Infrastructure.Messaging;

public static class CommandHandlers
{
    extension(WolverineOptions options)
    {
        /// <summary>
        /// Registers a handler, or a saga, of messages that are sent rather than invoked: nobody waits
        /// for the answer, so a failure is retried (<see cref="CommandRetryPolicy"/>). Each message
        /// type has its own durable local queue. The handler must tolerate a repeated message.
        /// </summary>
        public void AddCommandHandler<THandler>()
        {
            options.Discovery.IncludeType<THandler>();
            options.Policies.Add(new CommandRetryPolicy(typeof(THandler)));
        }
    }
}
