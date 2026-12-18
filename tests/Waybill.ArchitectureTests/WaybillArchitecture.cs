using System.Reflection;
using ArchUnitNET.Loader;
using Waybill.Billing.Api;
using Waybill.Billing.Application;
using Waybill.Billing.Contracts;
using Waybill.Billing.Domain;
using Waybill.Billing.Infrastructure;
using Waybill.BuildingBlocks.Api;
using Waybill.BuildingBlocks.Application;
using Waybill.BuildingBlocks.Infrastructure.Persistence;
using Waybill.Delivery.Api;
using Waybill.Delivery.Application;
using Waybill.Delivery.Contracts;
using Waybill.Delivery.Domain;
using Waybill.Delivery.Infrastructure;
using Waybill.Notifications.Api;
using Waybill.Notifications.Application;
using Waybill.Notifications.Domain;
using Waybill.Notifications.Infrastructure;
using Waybill.Pricing.Api;
using Waybill.Pricing.Application;
using Waybill.Pricing.Contracts;
using Waybill.Pricing.Domain;
using Waybill.Pricing.Infrastructure;
using Waybill.SharedKernel;
using Waybill.Shipments.Api;
using Waybill.Shipments.Application;
using Waybill.Shipments.Contracts;
using Waybill.Shipments.Domain;
using Waybill.Shipments.Infrastructure;
using Waybill.Tracking.Api;
using Waybill.Tracking.Application;
using Waybill.Tracking.Domain;
using Waybill.Tracking.Infrastructure;
using Architecture = ArchUnitNET.Domain.Architecture;

namespace Waybill.ArchitectureTests;

/// <summary>
/// The application's assemblies, grouped the way the rules speak of them: the shared ones
/// and each module. The API host is the composition root and may reference everything, so no rule
/// constrains it.
/// </summary>
internal static class WaybillArchitecture
{
    public static Assembly Kernel { get; } = typeof(Result<>).Assembly;

    public static Assembly[] BuildingBlockAssemblies { get; } =
    [
        typeof(ApiResults).Assembly,
        typeof(IIntegrationEventHandler<>).Assembly,
        typeof(ModuleDatabase).Assembly,
    ];

    public static IReadOnlyList<Module> Modules { get; } =
    [
        new(
            "Pricing",
            typeof(QuoteShipment).Assembly,
            [
                typeof(Tariff).Assembly,
                typeof(GetQuote).Assembly,
                typeof(PricingModule).Assembly,
                typeof(PricingEndpoints).Assembly,
            ]
        ),
        new(
            "Billing",
            typeof(AuthorizePayment).Assembly,
            [
                typeof(Payment).Assembly,
                typeof(BillingApplication).Assembly,
                typeof(BillingModule).Assembly,
                typeof(BillingEndpoints).Assembly,
            ]
        ),
        new(
            "Notifications",
            null,
            [
                typeof(Notification).Assembly,
                typeof(NotificationsApplication).Assembly,
                typeof(NotificationsModule).Assembly,
                typeof(NotificationEndpoints).Assembly,
            ]
        ),
        new(
            "Tracking",
            null,
            [
                typeof(TrackingEvent).Assembly,
                typeof(TrackingApplication).Assembly,
                typeof(TrackingModule).Assembly,
                typeof(TrackingEndpoints).Assembly,
            ]
        ),
        new(
            "Shipments",
            typeof(ShipmentConfirmed).Assembly,
            [
                typeof(Shipment).Assembly,
                typeof(ShipmentsApplication).Assembly,
                typeof(ShipmentsModule).Assembly,
                typeof(ShipmentEndpoints).Assembly,
            ]
        ),
        new(
            "Delivery",
            typeof(ParcelPickedUp).Assembly,
            [
                typeof(DeliveryJob).Assembly,
                typeof(DeliveryApplication).Assembly,
                typeof(DeliveryModule).Assembly,
                typeof(DeliveryEndpoints).Assembly,
            ]
        ),
    ];

    public static Architecture Architecture { get; } =
        new ArchLoader()
            .LoadAssemblies([
                Kernel,
                .. BuildingBlockAssemblies,
                .. Modules.SelectMany(module => module.Assemblies),
            ])
            .Build();

    public static Module ModuleNamed(string name) => Modules.Single(module => module.Name == name);
}
