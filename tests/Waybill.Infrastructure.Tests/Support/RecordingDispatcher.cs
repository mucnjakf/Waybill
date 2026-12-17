using Waybill.Application.Common.Events;
using Waybill.Domain.Common;

namespace Waybill.Infrastructure.Tests.Support;

/// <summary>Records what the unit of work dispatches instead of running handlers.</summary>
internal sealed class RecordingDispatcher : IDomainEventDispatcher
{
    public List<IDomainEvent> Dispatched { get; } = [];

    public Task DispatchAsync(IReadOnlyCollection<IDomainEvent> domainEvents)
    {
        Dispatched.AddRange(domainEvents);
        return Task.CompletedTask;
    }
}
