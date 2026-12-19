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

    extension(IMessageBus bus)
    {
        /// <summary>
        /// Sends a message to the service that listens for it and waits for the answer. When the wait
        /// ends, the broker drops a message it still has. It cannot recall one the service has
        /// already taken, so a message that must not be acted on late has to say until when it is
        /// valid.
        /// </summary>
        /// <exception cref="TimeoutException">No answer came in time.</exception>
        public Task<TAnswer> AskServiceAsync<TMessage, TAnswer>(
            TMessage message,
            TimeSpan timeout,
            CancellationToken cancellationToken
        )
            where TMessage : class
            where TAnswer : class =>
            bus.EndpointFor(new Uri($"rabbitmq://queue/{QueueOf<TMessage>()}"))
                .InvokeAsync<TAnswer>(message, cancellationToken, timeout);
    }

    private static string QueueOf<TMessage>() => typeof(TMessage).FullName!;
}
