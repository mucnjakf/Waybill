using Wolverine;
using Wolverine.Configuration;
using Wolverine.RabbitMQ;

namespace Waybill.BuildingBlocks.Infrastructure.Messaging;

public static class EventConsumerQueues
{
    /// <summary>How many events of different shipments a queue handles at the same time.</summary>
    private const PartitionSlots ParallelShipmentsPerQueue = PartitionSlots.Five;

    extension(WolverineOptions options)
    {
        /// <summary>
        /// Gives a consumer its own RabbitMQ queue and an inbox for it. Within the queue, the events of
        /// one shipment are handled one at a time, in order; different shipments are handled in
        /// parallel.
        /// </summary>
        public void AddEventConsumer(EventConsumer consumer)
        {
            options.Discovery.IncludeType(consumer.Handler);
            options
                .ListenToRabbitQueue(consumer.Queue, queue =>
                    queue.BindToEventsOf(consumer.Handler)
                )
                .AddStickyHandler(consumer.Handler)
                .PartitionProcessingByGroupId(ParallelShipmentsPerQueue)
                .UseDurableInbox();
        }
    }
}
