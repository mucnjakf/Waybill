using Microsoft.Extensions.DependencyInjection;

namespace Waybill.Shipments.Application;

public static class ShipmentsApplication
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers Shipments' use cases, the handler that records the outcome of a booking, and the
        /// handler of other modules' integration events.
        /// </summary>
        public IServiceCollection AddShipmentsApplication()
        {
            services.AddScoped<BookShipment>();
            services.AddScoped<BookingOutcomeHandler>();
            services.AddScoped<RedirectShipment>();
            services.AddScoped<CancelShipment>();
            services.AddScoped<GetShipment>();
            services.AddScoped<ShipmentProgress>();
            return services;
        }
    }
}
