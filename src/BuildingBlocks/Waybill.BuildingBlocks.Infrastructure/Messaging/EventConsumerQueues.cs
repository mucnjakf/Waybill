using Wolverine;
using Wolverine.Configuration;

namespace Waybill.BuildingBlocks.Infrastructure.Messaging;

public static class EventConsumerQueues
{
    /// <summary>How many events of different shipments a queue handles at the same time.</summary>
    private const PartitionSlots ParallelShipmentsPerQueue = PartitionSlots.Five;

    extension(WolverineOptions options)
    {
        /// <summary>
        /// Gives a consumer its own durable local queue. Within the queue, the events of one shipment
        /// are handled one at a time, in order; different shipments are handled in parallel.
        /// </summary>
        public void AddEventConsumer(EventConsumer consumer)
        {
            options.Discovery.IncludeType(consumer.Handler);
            options
                .LocalQueue(consumer.Queue)
                .AddStickyHandler(consumer.Handler)
                .PartitionProcessingByGroupId(ParallelShipmentsPerQueue);
        }
    }
}
