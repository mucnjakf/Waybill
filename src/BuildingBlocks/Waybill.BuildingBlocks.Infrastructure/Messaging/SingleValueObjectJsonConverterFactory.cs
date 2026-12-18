using System.Text.Json;
using System.Text.Json.Serialization;
using Waybill.SharedKernel;

namespace Waybill.BuildingBlocks.Infrastructure.Messaging;

/// <summary>
/// Writes a single-value object, such as a <see cref="ShipmentId"/>, as its bare value and reads it
/// back through its <c>From</c> factory, so that messages keep their strongly typed identifiers.
/// </summary>
internal sealed class SingleValueObjectJsonConverterFactory : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert) => ValueTypeOf(typeToConvert) is not null;

    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
    {
        var valueType = ValueTypeOf(typeToConvert)
            ?? throw new ArgumentException(
                $"{typeToConvert.Name} is not a single-value object.",
                nameof(typeToConvert)
            );
        var converterType = typeof(SingleValueObjectJsonConverter<,>).MakeGenericType(
            typeToConvert,
            valueType
        );
        return (JsonConverter)Activator.CreateInstance(converterType)!;
    }

    private static Type? ValueTypeOf(Type type) =>
        type.GetInterfaces()
            .SingleOrDefault(i =>
                i.IsGenericType
                && i.GetGenericTypeDefinition() == typeof(ISingleValueObject<,>)
                && i.GenericTypeArguments[0] == type
            )
            ?.GenericTypeArguments[1];
}
