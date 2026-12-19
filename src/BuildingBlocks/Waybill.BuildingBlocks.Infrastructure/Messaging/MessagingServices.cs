using System.Reflection;
using System.Text.Json;
using JasperFx;
using JasperFx.CodeGeneration.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Waybill.BuildingBlocks.Application;
using Waybill.BuildingBlocks.Infrastructure.Persistence;
using Waybill.SharedKernel;
using Wolverine;
using Wolverine.EntityFrameworkCore;
using Wolverine.ErrorHandling;
using Wolverine.Postgresql;
using Wolverine.RabbitMQ;

namespace Waybill.BuildingBlocks.Infrastructure.Messaging;

/// <summary>
/// Messaging on Wolverine. Integration events are stored in a transactional outbox together with the
/// change that raised them, and published to RabbitMQ after the commit, where each consuming context
/// has a queue. Within a queue, the events of one shipment are handled one at a time, in order;
/// different shipments are handled in parallel. Commands, which a saga sends one at a time per
/// shipment, have a durable queue per type: a local one within a service, one of RabbitMQ between
/// two.
/// </summary>
internal static class MessagingServices
{
    /// <summary>The database schema of the message store (outbox, inbox and dead letters).</summary>
    public const string Schema = "wolverine";

    private const string BrokerConnectionStringName = "rabbitmq";

    /// <summary>The transport asks for a name, but failed messages are kept in the database.</summary>
    private const string UnusedDeadLetterQueue = "dead-letters";

    /// <summary>
    /// The waits before retrying an event whose handler lost an optimistic concurrency race with
    /// another change to the same aggregate.
    /// </summary>
    private static readonly TimeSpan[] ConcurrencyRetryCooldowns =
    [
        TimeSpan.FromMilliseconds(50),
        TimeSpan.FromMilliseconds(250),
        TimeSpan.FromSeconds(1),
    ];

    extension(IServiceCollection services)
    {
        /// <param name="configuration">The database of the message store, and the broker.</param>
        /// <param name="hostAssembly">The assembly holding the generated handler code.</param>
        public void AddMessaging(IConfiguration configuration, Assembly hostAssembly)
        {
            var database = ModuleDatabase.ConnectionString(configuration);
            var broker = BrokerConnectionString(configuration);
            services.AddWolverine(ExtensionDiscovery.ManualOnly, options =>
                Configure(options, database, broker, hostAssembly)
            );
        }
    }

    private static void Configure(
        WolverineOptions options,
        string database,
        string broker,
        Assembly hostAssembly
    )
    {
        options.ServiceName = hostAssembly.GetName().Name!;
        options.ApplicationAssembly = hostAssembly;
        options.PersistMessagesWithPostgresql(database, Schema);
        options.AutoBuildMessageStorageOnStartup = AutoCreate.CreateOrUpdate;
        options.UseEntityFrameworkCoreTransactions();
        options.Policies.UseDurableLocalQueues();

        // A message leaves the outbox once it is sent. Without confirmations, that is when it has been
        // written to the connection, and a broker that crashes before storing it loses it.
        // A failed message stays in the database with the other messages, not in a queue of the broker.
        options
            .UseRabbitMq(new Uri(broker))
            .AutoProvision()
            .ConfigureChannelCreation(channel =>
            {
                channel.PublisherConfirmationsEnabled = true;
                channel.PublisherConfirmationTrackingEnabled = true;
            })
            .CustomizeDeadLetterQueueing(
                new DeadLetterQueue(UnusedDeadLetterQueue)
                {
                    Mode = DeadLetterQueueMode.WolverineStorage,
                }
            );
        options.Policies.UseDurableOutboxOnAllSendingEndpoints();
        options.PublishIntegrationEvents();

        // Contexts in one process, as in the integration tests, receive an event from several queues. By
        // its id alone, the inbox would take the second copy for a repeated one and drop it.
        options.Durability.MessageIdentity = MessageIdentity.IdAndDestination;
        options.UseSystemTextJsonForSerialization(ConfigureJson);

        // The handlers depend on the pooled DbContext and on typed HTTP clients, both registered
        // through factories, which the generated handler code resolves from the container.
        options.ServiceLocationPolicy = ServiceLocationPolicy.AlwaysAllowed;

        options.MessagePartitioning.ByMessage<IIntegrationEvent>(integrationEvent =>
            integrationEvent.ShipmentId.ToString()
        );

        options
            .Policies.ConfigureConventionalLocalRouting()
            .CustomizeQueues(
                (_, queue) =>
                    queue.MaximumParallelMessages(CommandHandlers.ParallelMessagesPerQueue)
            );

        // Each module adds its own handlers and event consumers.
        options.Discovery.DisableConventionalDiscovery();

        // Not retried in place: the event would hold up the one it waits for, which is in the same queue.
        options
            .OnException<EarlyEventException>()
            .ScheduleRetry(CommandRetryPolicy.Delays)
            .Then.MoveToErrorQueue();
        options
            .OnException<DbUpdateConcurrencyException>()
            .RetryWithCooldown(ConcurrencyRetryCooldowns)
            .Then.MoveToErrorQueue();
        options.OnAnyException().MoveToErrorQueue();
    }

    private static string BrokerConnectionString(IConfiguration configuration) =>
        configuration.GetConnectionString(BrokerConnectionStringName)
        ?? throw new InvalidOperationException(
            $"The connection string '{BrokerConnectionStringName}' is not configured."
        );

    /// <summary>The message serializer settings; tests read events back with them.</summary>
    internal static void ConfigureJson(JsonSerializerOptions json)
    {
        json.Converters.Add(new SingleValueObjectJsonConverterFactory());
        json.Converters.Add(new MoneyJsonConverter());
    }
}
