extern alias billing;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Waybill.Billing.Application;
using Waybill.Services.Tests.Support;

[assembly: AssemblyFixture(typeof(Waybill.Services.Tests.Billing.BillingServiceFactory))]

namespace Waybill.Services.Tests.Billing;

/// <summary>The Billing service, with the payment provider replaced by a fake.</summary>
public sealed class BillingServiceFactory : MessagingServiceFactory<billing::Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services =>
            services.Replace(
                ServiceDescriptor.Singleton<IPaymentProvider>(new FakePaymentProvider())
            )
        );
    }
}
