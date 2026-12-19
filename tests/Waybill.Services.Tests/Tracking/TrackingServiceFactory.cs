extern alias tracking;

using Waybill.Services.Tests.Support;

[assembly: AssemblyFixture(typeof(Waybill.Services.Tests.Tracking.TrackingServiceFactory))]

namespace Waybill.Services.Tests.Tracking;

public sealed class TrackingServiceFactory : MessagingServiceFactory<tracking::Program>;
