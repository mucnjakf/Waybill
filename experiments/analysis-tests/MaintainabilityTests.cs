namespace Waybill.Analysis.Tests;

public sealed class MaintainabilityTests
{
    private static readonly Maintainability S0 = new(100, 200, 10, 2);

    [Fact]
    public void CompositeAgainst_Itself_IsOne() => S0.CompositeAgainst(S0).Should().Be(1);

    [Fact]
    public void CompositeAgainst_OneMeasureASixteenth_IsHalf() =>
        (S0 with { Dependencies = 6.25 }).CompositeAgainst(S0).Should().BeApproximately(0.5, 1e-12);

    [Theory]
    [InlineData(0.75, 0.70, true)]
    [InlineData(0.76, 0.76, false)] // Not far enough below the monolith.
    [InlineData(0.60, 0.50, false)] // Too far above the microservices.
    public void SupportsH2_BothConditions_AreNeeded(double s1, double s2, bool supported) =>
        Maintainability.SupportsH2(s1, s2).Should().Be(supported);
}
