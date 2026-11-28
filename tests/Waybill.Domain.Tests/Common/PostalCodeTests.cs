using Waybill.Domain.Common;
using Waybill.Domain.Tests.Support;

namespace Waybill.Domain.Tests.Common;

public sealed class PostalCodeTests
{
    [Theory]
    [InlineData("10000")]
    [InlineData("21300")]
    [InlineData("00000")]
    public void Create_accepts_exactly_five_digits(string value) =>
        PostalCode.Create(value).ShouldSucceed().Value.Should().Be(value);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1000")]
    [InlineData("100000")]
    [InlineData("10a00")]
    [InlineData(" 1000")]
    public void Create_refuses_anything_else(string? value) =>
        PostalCode.Create(value).ShouldBeRefused().Reason.Should().Contain("digits");

    [Fact]
    public void Region_and_district_are_the_leading_digits()
    {
        var postalCode = PostalCode.From("21300");

        postalCode.Region.Should().Be(2);
        postalCode.District.Should().Be(21);
    }

    [Fact]
    public void From_throws_for_a_value_that_was_never_valid()
    {
        var act = () => PostalCode.From("abc");

        act.Should().Throw<DomainException>();
    }
}
