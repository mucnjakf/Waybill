extern alias delivery;

using Microsoft.AspNetCore.Hosting;
using Waybill.Services.Tests.Support;

[assembly: AssemblyFixture(typeof(Waybill.Services.Tests.Delivery.DeliveryServiceFactory))]

namespace Waybill.Services.Tests.Delivery;

/// <summary>The Delivery service, with small pickup slots on two days.</summary>
public sealed class DeliveryServiceFactory : MessagingServiceFactory<delivery::Program>
{
    public const int SlotCapacity = 10;

    /// <summary>The slots of this day are for the tests that need a free one.</summary>
    public static readonly DateOnly FirstDate = new(2027, 1, 4);

    /// <summary>The first slot of this day is filled by a test.</summary>
    public static readonly DateOnly SecondDate = FirstDate.AddDays(1);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("Waybill:PickupSlots:FirstDate", FirstDate.ToString("O"));
        builder.UseSetting("Waybill:PickupSlots:Days", "2");
        builder.UseSetting("Waybill:PickupSlots:Capacity", $"{SlotCapacity}");
    }
}
