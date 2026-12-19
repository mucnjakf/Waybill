using System.Reflection;
using JasperFx;
using JasperFx.CodeGeneration.Model;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Waybill.Application.Common.Events;
using Wolverine;
using Wolverine.EntityFrameworkCore;
using Wolverine.Postgresql;
using Wolverine.RabbitMQ;

namespace Waybill.Infrastructure.Messaging;

/// <summary>
/// Messaging on Wolverine. Integration events are stored in a transactional outbox together with the
/// change that raised them, and published to RabbitMQ after the commit.
/// </summary>
public static class MessagingServices
{
    /// <summary>The database schema of the message store (outbox, inbox and dead letters).</summary>
    private const string Schema = "wolverine";

    private const string BrokerConnectionStringName = "rabbitmq";

    /// <summary>The transport asks for a name, but failed messages are kept in the database.</summary>
    private const string UnusedDeadLetterQueue = "dead-letters";

    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the messaging. Call it after the database's migration is registered: hosted
        /// services start in that order, and an event kept from the last run may be delivered at once.
        /// </summary>
        /// <param name="configuration">The connection string of the broker.</param>
        /// <param name="database">The connection string of the database holding the message store.</param>
        /// <param name="hostAssembly">
        /// The host's assembly, which holds the message handler code generated ahead of time.
        /// </param>
        public void AddMessaging(
            IConfiguration configuration,
            string database,
            Assembly hostAssembly
        )
        {
            var broker = configuration.GetConnectionString(BrokerConnectionStringName)
                ?? throw new InvalidOperationException(
                    $"The connection string '{BrokerConnectionStringName}' is not configured."
                );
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
        options.Discovery.DisableConventionalDiscovery();
        options.PersistMessagesWithPostgresql(database, Schema);
        options.AutoBuildMessageStorageOnStartup = AutoCreate.CreateOrUpdate;
        options.UseEntityFrameworkCoreTransactions();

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

        // The handlers depend on the pooled DbContext and on typed HTTP clients, both registered
        // through factories, which the generated handler code resolves from the container.
        options.ServiceLocationPolicy = ServiceLocationPolicy.AlwaysAllowed;

        options.MessagePartitioning.ByMessage<IIntegrationEvent>(integrationEvent =>
            integrationEvent.ShipmentId.ToString()
        );
    }
}
