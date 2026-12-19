using Microsoft.Extensions.DependencyInjection;

namespace Waybill.Application.Pricing;

public static class PricingApplication
{
    extension(IServiceCollection services)
    {
        /// <summary>Registers Pricing's use cases. The repository comes from the infrastructure.</summary>
        public IServiceCollection AddPricingApplication()
        {
            services.AddScoped<GetQuote>();
            services.AddScoped<ListTariffs>();
            return services;
        }
    }
}
