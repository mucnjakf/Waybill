using Waybill.ExternalSystems.Simulation;

namespace Waybill.ExternalSystems.Tests;

public sealed class FailureScheduleTests
{
    [Theory]
    [InlineData("0", 0)]
    [InlineData("0.05", 50)]
    [InlineData("0.25", 250)]
    [InlineData("0.5", 500)]
    [InlineData("1", 1000)]
    public void Exactly_the_configured_share_of_requests_fails(string rate, int expectedFailures) =>
        Enumerable
            .Range(1, 1000)
            .Count(n =>
                ProviderSimulator.Fails(
                    n,
                    decimal.Parse(rate, System.Globalization.CultureInfo.InvariantCulture)
                )
            )
            .Should()
            .Be(expectedFailures);

    [Fact]
    public void Half_the_requests_fail_alternately_so_a_retry_succeeds() =>
        Enumerable
            .Range(1, 6)
            .Select(n => ProviderSimulator.Fails(n, 0.5m))
            .Should()
            .Equal(false, true, false, true, false, true);

    [Fact]
    public void Failures_are_spread_evenly_rather_than_bunched() =>
        Enumerable
            .Range(1, 8)
            .Select(n => ProviderSimulator.Fails(n, 0.25m))
            .Should()
            .Equal(false, false, false, true, false, false, false, true);
}
