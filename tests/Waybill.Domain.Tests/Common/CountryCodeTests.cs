using Waybill.Domain.Common;
using Waybill.Domain.Tests.Support;

namespace Waybill.Domain.Tests.Common;

public sealed class CountryCodeTests
{
    [Theory]
    [InlineData("HR", "HR")]
    [InlineData("si", "SI")]
    [InlineData("De", "DE")]
    public void Create_accepts_two_letters_and_stores_them_in_upper_case(
        string value,
        string expected
    ) => CountryCode.Create(value).ShouldSucceed().Value.Should().Be(expected);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("H")]
    [InlineData("HRV")]
    [InlineData("H1")]
    public void Create_refuses_anything_else(string? value) =>
        CountryCode.Create(value).ShouldBeRefused();

    [Fact]
    public void Codes_with_the_same_letters_are_equal() =>
        CountryCode.From("hr").Should().Be(CountryCode.From("HR"));
}
