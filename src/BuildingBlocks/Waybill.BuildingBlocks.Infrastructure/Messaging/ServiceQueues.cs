using Wolverine;
using Wolverine.RabbitMQ;

namespace Waybill.BuildingBlocks.Infrastructure.Messaging;

/// <summary>
/// The messages one service sends to another: commands and their answers. Each type has a durable
/// RabbitMQ queue of its own, named after the type. Both sides declare the queue, so a message waits
/// there even if its receiver is down or has never started.
/// </summary>
public static class ServiceQueues
{
    extension(WolverineOptions options)
    {
        /// <summary>Sends messages of this type to the service that listens for them.</summary>
        public void SendToService<TMessage>() =>
            options.PublishMessage<TMessage>().ToRabbitQueue(QueueOf<TMessage>());

        /// <summary>
        /// Receives messages of this type from another service. Their handler is registered with
        /// <see cref="CommandHandlers"/> and must tolerate a repeated message.
        /// </summary>
        public void ListenToService<TMessage>() =>
            options
                .ListenToRabbitQueue(QueueOf<TMessage>())
                .MaximumParallelMessages(CommandHandlers.ParallelMessagesPerQueue)
                .UseDurableInbox();
    }

    private static string QueueOf<TMessage>() => typeof(TMessage).FullName!;
}
