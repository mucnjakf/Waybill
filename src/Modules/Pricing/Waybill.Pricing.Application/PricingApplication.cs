using Microsoft.Extensions.DependencyInjection;

namespace Waybill.Pricing.Application;

public static class PricingApplication
{
    extension(IServiceCollection services)
    {
        /// <summary>Registers Pricing's use cases and the handler of its requests.</summary>
        public IServiceCollection AddPricingApplication()
        {
            services.AddScoped<GetQuote>();
            services.AddScoped<ListTariffs>();
            services.AddScoped<QuoteShipmentHandler>();
            return services;
        }
    }
}
