using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Waybill.BuildingBlocks.Infrastructure.Messaging;
using Waybill.BuildingBlocks.Infrastructure.Persistence;
using Waybill.Tracking.Application;
using Waybill.Tracking.Infrastructure.Persistence;
using Wolverine;

namespace Waybill.Tracking.Infrastructure;

public static class TrackingModule
{
    /// <summary>The queue on which Tracking receives the integration events it records.</summary>
    public static EventConsumer EventConsumer { get; } =
        new("tracking", typeof(TrackingTimelineUpdater));

    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the Tracking module: its use case, its database context and repository, the
        /// migration of its schema on start, and its consumer of other modules' integration events.
        /// </summary>
        public IServiceCollection AddTrackingModule(IConfiguration configuration)
        {
            var connectionString = ModuleDatabase.ConnectionString(configuration);

            services.AddTrackingApplication();
            services.AddDbContextPool<TrackingDbContext>(options =>
                TrackingDatabase.Configure(
                    (DbContextOptionsBuilder<TrackingDbContext>)options,
                    connectionString
                )
            );
            services.AddHostedService<DatabaseMigrator<TrackingDbContext>>();
            services.AddHealthChecks().AddDbContextCheck<TrackingDbContext>();
            services.AddScoped<InboxUnitOfWork<TrackingDbContext>>();
            services.AddScoped<ITrackingEventRepository, TrackingEventRepository>();
            services.ConfigureWolverine(options => options.AddEventConsumer(EventConsumer));
            return services;
        }
    }
}
