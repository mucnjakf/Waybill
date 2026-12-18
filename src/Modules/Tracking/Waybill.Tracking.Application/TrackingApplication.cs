using Microsoft.Extensions.DependencyInjection;

namespace Waybill.Tracking.Application;

public static class TrackingApplication
{
    extension(IServiceCollection services)
    {
        /// <summary>Registers Tracking's use case and the handler of the events it records.</summary>
        public IServiceCollection AddTrackingApplication()
        {
            services.AddScoped<GetTrackingTimeline>();
            services.AddScoped<TrackingTimelineUpdater>();
            return services;
        }
    }
}
