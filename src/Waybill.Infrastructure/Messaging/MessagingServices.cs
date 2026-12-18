using System.Reflection;
using System.Text.Json;
using JasperFx;
using JasperFx.CodeGeneration.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Waybill.BuildingBlocks.Infrastructure.Messaging;
using Waybill.SharedKernel;
using Wolverine;
using Wolverine.EntityFrameworkCore;
using Wolverine.ErrorHandling;
using Wolverine.Postgresql;

namespace Waybill.Infrastructure.Messaging;

/// <summary>
/// In-process messaging on Wolverine. Integration events are stored in a transactional outbox together
/// with the change that raised them, and delivered after the commit to one durable local queue per
/// consuming context. Within a queue, the events of one shipment are handled one at a time, in order;
/// different shipments are handled in parallel.
/// </summary>
internal static class MessagingServices
{
    /// <summary>The database schema of the message store (outbox, inbox and dead letters).</summary>
    public const string Schema = "wolverine";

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
        /// <param name="connectionString">The database of the message store.</param>
        /// <param name="hostAssembly">The assembly holding the generated handler code.</param>
        public void AddMessaging(string connectionString, Assembly hostAssembly) =>
            services.AddWolverine(ExtensionDiscovery.ManualOnly, options =>
                Configure(options, connectionString, hostAssembly)
            );
    }

    private static void Configure(
        WolverineOptions options,
        string connectionString,
        Assembly hostAssembly
    )
    {
        options.ServiceName = "waybill";
        options.ApplicationAssembly = hostAssembly;
        options.PersistMessagesWithPostgresql(connectionString, Schema);
        options.AutoBuildMessageStorageOnStartup = AutoCreate.CreateOrUpdate;
        options.UseEntityFrameworkCoreTransactions();
        options.Policies.UseDurableLocalQueues();
        options.UseSystemTextJsonForSerialization(ConfigureJson);

        // The handlers depend on the pooled DbContext and on typed HTTP clients, both registered
        // through factories, which the generated handler code resolves from the container.
        options.ServiceLocationPolicy = ServiceLocationPolicy.AlwaysAllowed;

        options.MessagePartitioning.ByMessage<IIntegrationEvent>(integrationEvent =>
            integrationEvent.ShipmentId.ToString()
        );

        options.Discovery.DisableConventionalDiscovery();
        foreach (var consumer in EventConsumers.All)
        {
            options.AddEventConsumer(consumer);
        }

        options
            .OnException<DbUpdateConcurrencyException>()
            .RetryWithCooldown(ConcurrencyRetryCooldowns)
            .Then.MoveToErrorQueue();
        options.OnAnyException().MoveToErrorQueue();
    }

    /// <summary>The message serializer settings; tests read events back with them.</summary>
    internal static void ConfigureJson(JsonSerializerOptions json)
    {
        json.Converters.Add(new SingleValueObjectJsonConverterFactory());
        json.Converters.Add(new MoneyJsonConverter());
    }
}
