using Waybill.Domain.Common;
using Waybill.Domain.Tests.Support;

namespace Waybill.Domain.Tests.Common;

public sealed class TrackingNumberTests
{
    [Fact]
    public void New_tracking_numbers_are_valid_and_distinct()
    {
        var first = TrackingNumber.New();
        var second = TrackingNumber.New();

        TrackingNumber.Create(first.Value).ShouldSucceed().Should().Be(first);
        first.Should().NotBe(second);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("WB12345678901")]
    [InlineData("WB1234567890123")]
    [InlineData("XX123456789012")]
    [InlineData("WB12345678901A")]
    public void Create_refuses_malformed_values(string? value) =>
        TrackingNumber.Create(value).ShouldBeRefused();

    [Fact]
    public void Create_accepts_the_prefix_followed_by_twelve_digits() =>
        TrackingNumber.Create("WB123456789012").ShouldSucceed().Value.Should().Be("WB123456789012");
}
