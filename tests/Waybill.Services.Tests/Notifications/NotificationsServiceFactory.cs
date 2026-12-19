extern alias notifications;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Waybill.Notifications.Application;
using Waybill.Services.Tests.Support;

[assembly: AssemblyFixture(
    typeof(Waybill.Services.Tests.Notifications.NotificationsServiceFactory)
)]

namespace Waybill.Services.Tests.Notifications;

/// <summary>The Notifications service, with the notification provider replaced by a fake.</summary>
public sealed class NotificationsServiceFactory : MessagingServiceFactory<notifications::Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services =>
            services.Replace(
                ServiceDescriptor.Singleton<INotificationProvider>(new FakeNotificationProvider())
            )
        );
    }
}
