using Waybill.Domain.Delivery;
using Waybill.Domain.Tests.Support;

namespace Waybill.Domain.Tests.Delivery;

public sealed class CourierIdTests
{
    [Theory]
    [InlineData(7, 0, "C07-1")]
    [InlineData(7, 1, "C07-2")]
    [InlineData(20, 2, "C20-1")]
    public void Consecutive_pickups_in_an_area_alternate_between_its_couriers(
        int area,
        int pickupSequence,
        string expected
    ) => CourierId.For(DeliveryArea.From(area), pickupSequence).Value.Should().Be(expected);

    [Theory]
    [InlineData("C01-1")]
    [InlineData("C20-2")]
    public void Create_accepts_valid_identifiers(string value) =>
        CourierId.Create(value).ShouldSucceed();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("C00-1")]
    [InlineData("C21-1")]
    [InlineData("C07-3")]
    [InlineData("X07-1")]
    [InlineData("C7-1")]
    public void Create_refuses_invalid_identifiers(string? value) =>
        CourierId.Create(value).ShouldBeRefused();
}
