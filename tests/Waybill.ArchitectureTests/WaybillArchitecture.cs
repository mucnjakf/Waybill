using System.Reflection;
using ArchUnitNET.Loader;
using Waybill.BuildingBlocks.Api;
using Waybill.BuildingBlocks.Infrastructure.Persistence;
using Waybill.Domain.Shipments;
using Waybill.Infrastructure;
using Waybill.Pricing.Api;
using Waybill.Pricing.Application;
using Waybill.Pricing.Contracts;
using Waybill.Pricing.Domain;
using Waybill.Pricing.Infrastructure;
using Waybill.SharedKernel;
using Architecture = ArchUnitNET.Domain.Architecture;

namespace Waybill.ArchitectureTests;

/// <summary>
/// The application's assemblies, grouped the way the rules speak of them: the shared ones, each
/// extracted module, and the contexts not yet extracted. The API host is the composition root and
/// may reference everything, so no rule constrains it.
/// </summary>
internal static class WaybillArchitecture
{
    public static Assembly Kernel { get; } = typeof(Result<>).Assembly;

    public static Assembly[] BuildingBlockAssemblies { get; } =
    [typeof(ApiResults).Assembly, typeof(ModuleDatabase).Assembly];

    public static Assembly PricingContracts { get; } = typeof(QuoteShipment).Assembly;

    /// <summary>Pricing's assemblies other than its contracts.</summary>
    public static Assembly[] PricingInternals { get; } =
    [
        typeof(Tariff).Assembly,
        typeof(GetQuote).Assembly,
        typeof(PricingModule).Assembly,
        typeof(PricingEndpoints).Assembly,
    ];

    /// <summary>The contexts not yet extracted into modules: S0's layer projects.</summary>
    public static Assembly[] Monolith { get; } =
    [
        typeof(Shipment).Assembly,
        typeof(Application.ApplicationServices).Assembly,
        typeof(InfrastructureServices).Assembly,
    ];

    public static Architecture Architecture { get; } =
        new ArchLoader()
            .LoadAssemblies([
                Kernel,
                .. BuildingBlockAssemblies,
                PricingContracts,
                .. PricingInternals,
                .. Monolith,
            ])
            .Build();
}
