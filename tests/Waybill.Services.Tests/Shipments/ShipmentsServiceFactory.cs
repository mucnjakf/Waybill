extern alias shipments;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Waybill.Services.Tests.Support;
using Waybill.Shipments.Application;

[assembly: AssemblyFixture(typeof(Waybill.Services.Tests.Shipments.ShipmentsServiceFactory))]

namespace Waybill.Services.Tests.Shipments;

/// <summary>
/// The Shipments service, with the Pricing, the Billing and the Delivery service replaced by fakes the
/// tests can steer.
/// </summary>
public sealed class ShipmentsServiceFactory : MessagingServiceFactory<shipments::Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services =>
        {
            services.Replace(ServiceDescriptor.Singleton<IPricing>(new FakePricing()));
            services.AddHostedService<FakeBilling>();
            services.AddSingleton<FakeDelivery>();
            services.AddHostedService(provider => provider.GetRequiredService<FakeDelivery>());
            services.Replace(
                ServiceDescriptor.Singleton<IDelivery>(provider =>
                    provider.GetRequiredService<FakeDelivery>()
                )
            );
        });
    }
}
