namespace Waybill.Analysis.Tests;

public sealed class OperationalComplexityTests
{
    private static readonly OperationalComplexity S0 = new(1, 3, 100, 20, 10);

    [Fact]
    public void CompositeAgainst_Itself_IsOne() => S0.CompositeAgainst(S0).Should().Be(1);

    [Fact]
    public void CompositeAgainst_OneMeasureThirtyTwoTimes_IsTwo() =>
        (S0 with { DescriptorLines = 3200 })
            .CompositeAgainst(S0)
            .Should()
            .BeApproximately(2, 1e-12);

    [Fact]
    public void CountLines_LeavesOutBlankLinesAndComments() =>
        OperationalComplexity
            .CountLines("services:\r\n\r\n  # the database\r\n  postgres:\n    image: x # kept\n")
            .Should()
            .Be(3);
}
