using System.Text.Json;
using System.Text.Json.Serialization;
using Waybill.SharedKernel;

namespace Waybill.BuildingBlocks.Infrastructure.Messaging;

/// <summary>Converts one single-value object type; created by <see cref="SingleValueObjectJsonConverterFactory"/>.</summary>
internal sealed class SingleValueObjectJsonConverter<TObject, TValue> : JsonConverter<TObject>
    where TObject : class, ISingleValueObject<TObject, TValue>
    where TValue : notnull
{
    public override TObject Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    ) =>
        TObject.From(
            JsonSerializer.Deserialize<TValue>(ref reader, options)
                ?? throw new JsonException($"A {typeof(TObject).Name} cannot be null.")
        );

    public override void Write(
        Utf8JsonWriter writer,
        TObject value,
        JsonSerializerOptions options
    ) => JsonSerializer.Serialize(writer, value.Value, options);
}
