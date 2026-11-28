using Waybill.Domain.Common;
using Waybill.Domain.Delivery;

namespace Waybill.Domain.Tests.Delivery;

public sealed class DeliveryAreaTests
{
    [Theory]
    [InlineData("10000", 11)]
    [InlineData("19999", 20)]
    [InlineData("20000", 1)]
    [InlineData("00000", 1)]
    public void The_area_follows_from_the_postal_district(string postalCode, int expectedArea) =>
        DeliveryArea.For(PostalCode.From(postalCode)).Value.Should().Be(expectedArea);

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    public void From_throws_outside_the_valid_range(int value)
    {
        var act = () => DeliveryArea.From(value);

        act.Should().Throw<DomainException>();
    }
}
