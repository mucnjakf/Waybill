using Waybill.Domain.Delivery;
using Waybill.Domain.Tests.Support;

namespace Waybill.Domain.Tests.Delivery;

public sealed class PickupCodeTests
{
    [Fact]
    public void A_new_code_is_valid()
    {
        var code = PickupCode.New();

        PickupCode.Create(code.Value).ShouldSucceed().Should().Be(code);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("12345")]
    [InlineData("1234567")]
    [InlineData("12345A")]
    public void Create_refuses_malformed_values(string? value) =>
        PickupCode.Create(value).ShouldBeRefused();
}
