using Waybill.Domain.Tests.Support;
using Waybill.SharedKernel;

namespace Waybill.Domain.Tests.Common;

public sealed class ResultSequencesTests
{
    [Fact]
    public void Successes_give_every_value_in_order()
    {
        Result<Money>[] results = [Money.Eur(1m), Money.Eur(2m)];

        results.AllOrFirstRefusal().ShouldSucceed().Should().Equal(Money.Eur(1m), Money.Eur(2m));
    }

    [Fact]
    public void A_refusal_gives_the_first_refusal()
    {
        Result<Money>[] results =
        [
            Money.Eur(1m),
            new RuleViolation("first"),
            new RuleViolation("second"),
        ];

        results.AllOrFirstRefusal().ShouldBeRefused().Reason.Should().Be("first");
    }

    [Fact]
    public void No_results_give_no_values() =>
        Array.Empty<Result<Money>>().AllOrFirstRefusal().ShouldSucceed().Should().BeEmpty();
}
