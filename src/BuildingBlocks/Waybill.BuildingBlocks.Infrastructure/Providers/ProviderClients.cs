using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Waybill.BuildingBlocks.Infrastructure.Providers;

public static class ProviderClients
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the HTTP client of an external provider or of another service: its address from
        /// the configuration section, checked on start, and the provider resilience settings.
        /// </summary>
        /// <param name="section">The configuration section that holds the provider's address.</param>
        public IServiceCollection AddProviderClient<TProvider, TClient>(string section)
            where TProvider : class
            where TClient : class, TProvider
        {
            services
                .AddOptions<ProviderOptions>(section)
                .BindConfiguration(section)
                .ValidateDataAnnotations()
                .ValidateOnStart();
            services
                .AddHttpClient<TProvider, TClient>(section, (serviceProvider, httpClient) =>
                    httpClient.BaseAddress = serviceProvider
                        .GetRequiredService<IOptionsMonitor<ProviderOptions>>()
                        .Get(section)
                        .BaseAddress
                )
                .AddProviderResilience();
            return services;
        }
    }
}
