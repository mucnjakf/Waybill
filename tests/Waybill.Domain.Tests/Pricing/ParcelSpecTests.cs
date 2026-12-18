using Waybill.Domain.Shipments;
using Waybill.Domain.Tests.Support;
using Waybill.Pricing.Domain;

namespace Waybill.Domain.Tests.Pricing;

public sealed class ParcelSpecTests
{
    public static TheoryData<decimal> InvalidWeights => [0m, -1m, 30.01m];

    [Fact]
    public void Create_accepts_the_largest_parcel_that_can_be_booked()
    {
        var spec = ParcelSpec
            .Create(Parcel.MaxWeightKg, Parcel.MaxSideCm, Parcel.MaxSideCm, Parcel.MaxSideCm)
            .ShouldSucceed();

        spec.WeightKg.Should().Be(30m);
        spec.LengthCm.Should().Be(200);
    }

    [Theory]
    [MemberData(nameof(InvalidWeights))]
    public void Create_refuses_weights_outside_the_allowed_range(decimal weightKg) =>
        ParcelSpec.Create(weightKg, 30, 20, 10).ShouldBeRefused().Reason.Should().Contain("weigh");

    [Theory]
    [InlineData(0, 20, 10)]
    [InlineData(30, 201, 10)]
    [InlineData(30, 20, -5)]
    public void Create_refuses_sides_outside_the_allowed_range(
        int lengthCm,
        int widthCm,
        int heightCm
    ) =>
        ParcelSpec
            .Create(2m, lengthCm, widthCm, heightCm)
            .ShouldBeRefused()
            .Reason.Should()
            .Contain("side");
}
