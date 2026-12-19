using Waybill.Application.Common.Events;
using Wolverine;
using Wolverine.Configuration;
using Wolverine.ErrorHandling;
using Wolverine.RabbitMQ;

namespace Waybill.Infrastructure.Messaging;

public static class EventConsumerQueues
{
    /// <summary>How many events of different shipments a queue handles at the same time.</summary>
    private const PartitionSlots ParallelShipmentsPerQueue = PartitionSlots.Five;

    /// <summary>The waits before an event that came too early is handled again.</summary>
    private static readonly TimeSpan[] EarlyEventDelays =
    [
        TimeSpan.FromSeconds(5),
        TimeSpan.FromSeconds(30),
        TimeSpan.FromMinutes(2),
    ];

    extension(WolverineOptions options)
    {
        /// <summary>
        /// Lets a handler receive the integration events it handles, over a RabbitMQ queue with an
        /// inbox. The events of one shipment are handled one at a time, in order; different shipments
        /// are handled in parallel.
        /// </summary>
        public void AddEventConsumer(string queueName, Type handler)
        {
            options.Discovery.IncludeType(handler);
            options
                .ListenToRabbitQueue(queueName, queue => queue.BindToEventsOf(handler))
                .AddStickyHandler(handler)
                .PartitionProcessingByGroupId(ParallelShipmentsPerQueue)
                .UseDurableInbox();

            // Not retried in place: the event would hold up the one it waits for, in the same queue.
            options
                .OnException<EarlyEventException>()
                .ScheduleRetry(EarlyEventDelays)
                .Then.MoveToErrorQueue();
            options.OnAnyException().MoveToErrorQueue();
        }
    }
}
