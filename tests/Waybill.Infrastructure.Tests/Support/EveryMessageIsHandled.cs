using System.Collections.Concurrent;
using Waybill.Billing.Infrastructure;
using Waybill.BuildingBlocks.Application;
using Waybill.Notifications.Infrastructure;
using Waybill.SharedKernel;
using Waybill.Shipments.Infrastructure;
using Waybill.Tracking.Infrastructure;
using Wolverine.Tracking;

namespace Waybill.Infrastructure.Tests.Support;

/// <summary>
/// Met when every message sent has been handled, an integration event by each of its consumers. The
/// library on its own takes a published event for done as soon as its first consumer is.
/// </summary>
internal sealed class EveryMessageIsHandled : ITrackedCondition
{
    private static readonly Type[] EventHandlers =
    [
        ShipmentsModule.EventConsumer.Handler,
        BillingModule.EventConsumer.Handler,
        TrackingModule.EventConsumer.Handler,
        NotificationsModule.EventConsumer.Handler,
    ];

    /// <summary>How often each message sent still has to be handled.</summary>
    private readonly ConcurrentDictionary<Guid, int> _outstanding = new();

    public void Record(EnvelopeRecord record)
    {
        if (record.Envelope is not { } envelope)
        {
            return;
        }

        switch (record.MessageEventType)
        {
            case MessageEventType.Sent:
                Add(envelope.Id, HandlersOf(record.Message));
                break;
            case MessageEventType.MessageSucceeded or MessageEventType.MovedToErrorQueue:
                Add(envelope.Id, -1);
                break;
        }
    }

    public bool IsCompleted() => _outstanding.Values.All(count => count <= 0);

    private void Add(Guid message, int count) =>
        _outstanding.AddOrUpdate(message, count, (_, current) => current + count);

    private static int HandlersOf(object? message)
    {
        if (message is not IIntegrationEvent integrationEvent)
        {
            return 1;
        }

        var handler = typeof(IIntegrationEventHandler<>).MakeGenericType(
            integrationEvent.GetType()
        );
        return EventHandlers.Count(candidate => candidate.IsAssignableTo(handler));
    }
}
