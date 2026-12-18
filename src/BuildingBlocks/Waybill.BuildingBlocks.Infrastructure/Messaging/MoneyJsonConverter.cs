using System.Text.Json;
using System.Text.Json.Serialization;
using Waybill.SharedKernel;

namespace Waybill.BuildingBlocks.Infrastructure.Messaging;

/// <summary>
/// Writes <see cref="Money"/> as its amount and currency code, and reads it back through the factory
/// of its currency, which keeps the rounding rules of the domain.
/// </summary>
internal sealed class MoneyJsonConverter : JsonConverter<Money>
{
    private const string AmountProperty = "amount";

    private const string CurrencyProperty = "currency";

    public override Money Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    )
    {
        using var document = JsonDocument.ParseValue(ref reader);
        var root = document.RootElement;
        var amount = root.GetProperty(AmountProperty).GetDecimal();
        var currency = Enum.Parse<Currency>(root.GetProperty(CurrencyProperty).GetString()!);
        return currency switch
        {
            Currency.Eur => Money.Eur(amount),
        };
    }

    public override void Write(Utf8JsonWriter writer, Money value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        writer.WriteNumber(AmountProperty, value.Amount);
        writer.WriteString(CurrencyProperty, value.Currency.ToString());
        writer.WriteEndObject();
    }
}
