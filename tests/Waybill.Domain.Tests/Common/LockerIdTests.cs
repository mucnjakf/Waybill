using Waybill.Domain.Common;
using Waybill.Domain.Tests.Support;

namespace Waybill.Domain.Tests.Common;

public sealed class LockerIdTests
{
    [Fact]
    public void Create_accepts_an_area_and_a_number() =>
        LockerId.Create("L02-1").ShouldSucceed().Value.Should().Be("L02-1");

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("L2-1")]
    [InlineData("L02-")]
    [InlineData("L02-12")]
    [InlineData("X02-1")]
    [InlineData("LA2-1")]
    [InlineData("L02-A")]
    public void Create_refuses_malformed_values(string? value) =>
        LockerId.Create(value).ShouldBeRefused();
}
