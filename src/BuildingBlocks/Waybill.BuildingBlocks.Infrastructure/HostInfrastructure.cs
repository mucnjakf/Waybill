using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using Waybill.BuildingBlocks.Infrastructure.Messaging;
using Waybill.BuildingBlocks.Infrastructure.Persistence;

namespace Waybill.BuildingBlocks.Infrastructure;

public static class HostInfrastructure
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers what the modules of one host share: the clock and the tracing of their database
        /// calls.
        /// </summary>
        public IServiceCollection AddHostInfrastructure()
        {
            services.Replace(ServiceDescriptor.Singleton<TimeProvider>(new DatabaseTimeProvider()));
            services.AddOpenTelemetry().WithTracing(tracing => tracing.AddNpgsql());
            return services;
        }

        /// <summary>
        /// The same, and the messaging. Call it after the modules: hosted services start in the order
        /// they are registered, so every schema is migrated before the messaging starts and may
        /// deliver an event kept from the last run.
        /// </summary>
        /// <param name="configuration">The connection strings of the database and the broker.</param>
        /// <param name="hostAssembly">
        /// The host's assembly, which holds the message handler code generated ahead of time
        /// (<c>Internal/Generated</c>, written by <c>dotnet run -- codegen write</c>).
        /// </param>
        public IServiceCollection AddHostInfrastructure(
            IConfiguration configuration,
            Assembly hostAssembly
        )
        {
            services.AddHostInfrastructure();
            services.AddMessaging(configuration, hostAssembly);
            return services;
        }
    }
}
