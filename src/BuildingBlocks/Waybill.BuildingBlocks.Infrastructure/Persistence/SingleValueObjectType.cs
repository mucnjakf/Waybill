using System.Reflection;
using Waybill.SharedKernel;

namespace Waybill.BuildingBlocks.Infrastructure.Persistence;

/// <summary>
/// A single-value object type found in the domain, with the converter that stores it. Finding them by
/// reflection means a new identifier or code is mapped without anyone having to remember it.
/// </summary>
internal sealed record SingleValueObjectType(Type Type, Type ConverterType)
{
    public static IEnumerable<SingleValueObjectType> In(Assembly assembly) =>
        from type in assembly.GetTypes()
        where type is { IsClass: true, IsAbstract: false }
        from contract in type.GetInterfaces()
        where
            contract.IsGenericType
            && contract.GetGenericTypeDefinition() == typeof(ISingleValueObject<,>)
        let valueType = contract.GetGenericArguments()[1]
        select new SingleValueObjectType(
            type,
            typeof(SingleValueObjectConverter<,>).MakeGenericType(type, valueType)
        );
}
