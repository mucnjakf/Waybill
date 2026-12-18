using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Waybill.SharedKernel;

namespace Waybill.BuildingBlocks.Infrastructure.Persistence;

/// <summary>
/// The storage conventions every module's model follows: enums as their names, and single-value
/// objects as their primitive value, found by reflection in the shared kernel and the given assemblies
/// of the module (its domain, and its contracts if they define identifiers it stores).
/// </summary>
public static class ModelConventions
{
    public static void Apply(
        ModelConfigurationBuilder configurationBuilder,
        params IEnumerable<Assembly> moduleAssemblies
    )
    {
        configurationBuilder.Properties<Enum>().HaveConversion<string>();
        Assembly[] assemblies = [typeof(ShipmentId).Assembly, .. moduleAssemblies];
        foreach (var valueObject in assemblies.Distinct().SelectMany(SingleValueObjectType.In))
        {
            configurationBuilder
                .Properties(valueObject.Type)
                .HaveConversion(valueObject.ConverterType);
        }
    }
}
