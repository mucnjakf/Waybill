using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Waybill.Application.Common.Events;
using Waybill.Application.Tests.Support;
using Waybill.Domain.Common;
using Waybill.Domain.Shipments.Events;

namespace Waybill.Application.Tests.Common;

public sealed class DomainEventDispatcherTests
{
    public static TheoryData<Type> DomainEventTypes =>
        [
            .. typeof(ShipmentRejected)
                .Assembly.GetTypes()
                .Where(type => type.IsAssignableTo(typeof(IDomainEvent)) && !type.IsAbstract),
        ];

    [Theory]
    [MemberData(nameof(DomainEventTypes))]
    public async Task Every_domain_event_has_a_dispatch_route(Type eventType)
    {
        var domainEvent = (IDomainEvent)RuntimeHelpers.GetUninitializedObject(eventType);
        var dispatcher = DispatcherWith(_ => { });

        var dispatch = () => dispatcher.DispatchAsync([domainEvent]);

        await dispatch.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Handlers_run_in_registration_order()
    {
        List<string> calls = [];
        var dispatcher = DispatcherWith(services =>
        {
            services.AddSingleton<IDomainEventHandler<ShipmentRejected>>(
                new Recording("first", calls)
            );
            services.AddSingleton<IDomainEventHandler<ShipmentRejected>>(
                new Recording("second", calls)
            );
        });

        await dispatcher.DispatchAsync([Rejected()]);

        calls.Should().Equal("first", "second");
    }

    [Fact]
    public async Task A_failing_handler_does_not_stop_the_others()
    {
        List<string> calls = [];
        var dispatcher = DispatcherWith(services =>
        {
            services.AddSingleton<IDomainEventHandler<ShipmentRejected>>(new Failing());
            services.AddSingleton<IDomainEventHandler<ShipmentRejected>>(
                new Recording("after", calls)
            );
        });

        await dispatcher.DispatchAsync([Rejected()]);

        calls.Should().Equal("after");
    }

    private static DomainEventDispatcher DispatcherWith(Action<IServiceCollection> register)
    {
        var services = new ServiceCollection();
        register(services);
        return new DomainEventDispatcher(
            services.BuildServiceProvider(),
            NullLogger<DomainEventDispatcher>.Instance
        );
    }

    private static ShipmentRejected Rejected() =>
        new(ShipmentId.New(TestData.Now), TrackingNumber.New(), "Card expired", TestData.Now);

    private sealed class Recording(string name, List<string> calls)
        : IDomainEventHandler<ShipmentRejected>
    {
        public Task HandleAsync(ShipmentRejected domainEvent, CancellationToken cancellationToken)
        {
            calls.Add(name);
            return Task.CompletedTask;
        }
    }

    private sealed class Failing : IDomainEventHandler<ShipmentRejected>
    {
        public Task HandleAsync(
            ShipmentRejected domainEvent,
            CancellationToken cancellationToken
        ) => throw new InvalidOperationException("Handler failure");
    }
}
