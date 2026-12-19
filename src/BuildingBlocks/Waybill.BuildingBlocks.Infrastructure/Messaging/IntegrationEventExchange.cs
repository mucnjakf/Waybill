using Waybill.BuildingBlocks.Application;
using Waybill.SharedKernel;
using Wolverine;
using Wolverine.RabbitMQ;

namespace Waybill.BuildingBlocks.Infrastructure.Messaging;

/// <summary>
/// The RabbitMQ exchange every integration event is published to, under its type as the key. A
/// publisher knows nothing of its consumers: each consumer binds its queue to the events its handler
/// declares.
/// </summary>
internal static class IntegrationEventExchange
{
    private const string Name = "waybill.events";

    extension(WolverineOptions options)
    {
        public void PublishIntegrationEvents() =>
            options.PublishMessagesToRabbitMqExchange<IIntegrationEvent>(Name, integrationEvent =>
                KeyOf(integrationEvent.GetType())
            );
    }

    extension(IRabbitMqQueue queue)
    {
        /// <summary>Lets the queue receive every event the handler handles.</summary>
        public void BindToEventsOf(Type handler)
        {
            foreach (var eventType in EventsOf(handler))
            {
                queue.BindExchange(Name, KeyOf(eventType));
            }
        }
    }

    private static string KeyOf(Type eventType) => eventType.FullName!;

    private static IEnumerable<Type> EventsOf(Type handler) =>
        handler
            .GetInterfaces()
            .Where(i =>
                i.IsGenericType
                && i.GetGenericTypeDefinition() == typeof(IIntegrationEventHandler<>)
            )
            .Select(i => i.GenericTypeArguments[0]);
}
