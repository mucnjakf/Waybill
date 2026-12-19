extern alias pricing;

using Waybill.Services.Tests.Support;

[assembly: AssemblyFixture(typeof(Waybill.Services.Tests.Pricing.PricingServiceFactory))]

namespace Waybill.Services.Tests.Pricing;

public sealed class PricingServiceFactory : ServiceFactory<pricing::Program>;
