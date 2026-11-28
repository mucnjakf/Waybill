using Waybill.Domain.Shipments;
using Waybill.Domain.Tests.Support;

namespace Waybill.Domain.Tests.Shipments;

public sealed class ParcelTests
{
    public static TheoryData<decimal> InvalidWeights => [0m, -1m, 30.01m];

    [Fact]
    public void Create_accepts_the_largest_allowed_parcel()
    {
        var parcel = Parcel
            .Create(Parcel.MaxWeightKg, Parcel.MaxSideCm, Parcel.MaxSideCm, Parcel.MaxSideCm)
            .ShouldSucceed();

        parcel.WeightKg.Should().Be(30m);
        parcel.LengthCm.Should().Be(200);
    }

    [Theory]
    [MemberData(nameof(InvalidWeights))]
    public void Create_refuses_weights_outside_the_allowed_range(decimal weightKg) =>
        Parcel.Create(weightKg, 30, 20, 10).ShouldBeRefused().Reason.Should().Contain("weigh");

    [Theory]
    [InlineData(0, 20, 10)]
    [InlineData(30, 201, 10)]
    [InlineData(30, 20, -5)]
    public void Create_refuses_sides_outside_the_allowed_range(
        int lengthCm,
        int widthCm,
        int heightCm
    ) =>
        Parcel
            .Create(2m, lengthCm, widthCm, heightCm)
            .ShouldBeRefused()
            .Reason.Should()
            .Contain("side");
}
