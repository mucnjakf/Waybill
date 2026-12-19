using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Waybill.Billing.Application;
using Waybill.Billing.Contracts;
using Waybill.Billing.Infrastructure.Persistence;
using Waybill.Billing.Infrastructure.Providers;
using Waybill.BuildingBlocks.Infrastructure.Messaging;
using Waybill.BuildingBlocks.Infrastructure.Persistence;
using Waybill.BuildingBlocks.Infrastructure.Providers;
using Wolverine;

namespace Waybill.Billing.Infrastructure;

public static class BillingModule
{
    /// <summary>The queue on which Billing receives the integration events that settle payments.</summary>
    public static EventConsumer EventConsumer { get; } = new("billing", typeof(PaymentSettlement));

    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the Billing module: its use case and payment steps, its database context and
        /// repository, the migration of its schema on start, the payment provider's client, the
        /// handlers that answer the payment requests of a booking, and its consumer of other modules'
        /// integration events.
        /// </summary>
        public IServiceCollection AddBillingModule(IConfiguration configuration)
        {
            var connectionString = ModuleDatabase.ConnectionString(configuration);

            services.AddBillingApplication();
            services.AddDbContextPool<BillingDbContext>(options =>
                BillingDatabase.Configure(
                    (DbContextOptionsBuilder<BillingDbContext>)options,
                    connectionString
                )
            );
            services.AddHostedService<DatabaseMigrator<BillingDbContext>>();
            services.AddHealthChecks().AddDbContextCheck<BillingDbContext>();
            services.AddScoped<IPaymentRepository, PaymentRepository>();
            services.AddScoped<IBillingUnitOfWork, BillingUnitOfWork>();
            services.AddProviderClient<IPaymentProvider, PaymentProviderClient>(
                PaymentProviderClient.Section
            );
            services.ConfigureWolverine(options =>
            {
                options.AddCommandHandler<AuthorizePaymentHandler>();
                options.AddCommandHandler<VoidPaymentHandler>();
                options.ListenToService<AuthorizePayment>();
                options.ListenToService<VoidPayment>();
                options.SendToService<PaymentAuthorized>();
                options.SendToService<PaymentRefused>();
                options.AddEventConsumer(EventConsumer);
            });
            return services;
        }
    }
}
