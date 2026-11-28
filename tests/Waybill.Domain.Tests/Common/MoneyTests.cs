using Waybill.Domain.Common;

namespace Waybill.Domain.Tests.Common;

public sealed class MoneyTests
{
    public static TheoryData<decimal, decimal> RoundingCases =>
        new()
        {
            { 2.345m, 2.35m },
            { 2.344m, 2.34m },
            { -1.005m, -1.01m },
        };

    [Theory]
    [MemberData(nameof(RoundingCases))]
    public void Amounts_are_rounded_to_whole_cents_away_from_zero(
        decimal amount,
        decimal expected
    ) => Money.Eur(amount).Amount.Should().Be(expected);

    [Fact]
    public void Adding_amounts_in_the_same_currency_sums_them() =>
        Money.Eur(1.10m).Add(Money.Eur(2.25m)).Should().Be(Money.Eur(3.35m));

    [Fact]
    public void Multiplying_rounds_the_result_to_cents() =>
        Money.Eur(14.00m).Multiply(1.6m * 2.2m).Should().Be(Money.Eur(49.28m));

    [Fact]
    public void Zero_is_zero_euros() => Money.Zero.Should().Be(Money.Eur(0m));
}
