using System.Collections.Concurrent;
using Waybill.Application.Common.Events;

namespace Waybill.Infrastructure.Tests.Support;

/// <summary>The integration events that arrived at a consumer outside the monolith, in order.</summary>
public sealed class PublishedEvents
{
    /// <summary>The first event compiles its handler, which takes a few seconds.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    private readonly ConcurrentQueue<IIntegrationEvent> _received = new();

    public IReadOnlyCollection<IIntegrationEvent> Received => _received;

    public void Add(IIntegrationEvent integrationEvent) => _received.Enqueue(integrationEvent);

    /// <returns>The types of the events, once at least <paramref name="count"/> have arrived.</returns>
    public async Task<IReadOnlyList<Type>> EventuallyAsync(int count)
    {
        using var timeout = new CancellationTokenSource(Timeout);
        while (_received.Count < count)
        {
            await Task.Delay(50, timeout.Token);
        }

        return [.. _received.Select(integrationEvent => integrationEvent.GetType())];
    }
}
