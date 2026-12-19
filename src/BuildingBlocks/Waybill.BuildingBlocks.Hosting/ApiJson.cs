using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http.Json;

namespace Waybill.BuildingBlocks.Hosting;

/// <summary>
/// The JSON contract of the public API: enums as their names (numbers are refused), and missing or
/// null required members refused, so that a request body that deserialises is complete.
/// </summary>
internal static class ApiJson
{
    public static void Configure(JsonOptions options)
    {
        options.SerializerOptions.Converters.Add(
            new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false)
        );
        options.SerializerOptions.RespectNullableAnnotations = true;
        options.SerializerOptions.RespectRequiredConstructorParameters = true;
        options.SerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
        options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.Never;
        options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    }
}
