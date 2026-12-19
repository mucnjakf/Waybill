namespace Waybill.Domain.Common;

/// <summary>An amount in a currency, rounded to whole cents. Created only through the factories.</summary>
public sealed record Money
{
    private Money() { }

    private Money(decimal amount, Currency currency)
    {
        Amount = amount;
        Currency = currency;
    }

    public decimal Amount { get; private init; }

    public Currency Currency { get; private init; }

    public static Money Zero { get; } = new(0m, Currency.Eur);

    public static Money Eur(decimal amount) => new(Round(amount), Currency.Eur);

    public Money Add(Money other)
    {
        if (Currency != other.Currency)
        {
            throw new DomainException(
                $"Cannot add an amount in {other.Currency} to one in {Currency}."
            );
        }

        return new Money(Amount + other.Amount, Currency);
    }

    public Money Multiply(decimal factor) => new(Round(Amount * factor), Currency);

    private static decimal Round(decimal amount) =>
        decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
}
