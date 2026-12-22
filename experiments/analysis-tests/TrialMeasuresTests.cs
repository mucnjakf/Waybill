using Waybill.Harness;

namespace Waybill.Analysis.Tests;

public sealed class TrialMeasuresTests
{
    /// <summary>1 EUR per core and 1 EUR per GiB in a month of 730 hours.</summary>
    private static readonly PriceList OneEuroEach = new()
    {
        Source = "invented",
        Date = new DateOnly(2026, 12, 22),
        EurPerVcpuSecond = 1 / (730.0 * 3600),
        EurPerGibSecond = 1 / (730.0 * 3600),
    };

    [Fact]
    public void Read_FilesOfATrial_GiveItsMeasures()
    {
        var folder = Directory.CreateTempSubdirectory("waybill-analysis-");
        try
        {
            InventedTrial.WriteTo(folder.FullName);

            var measures = TrialMeasures.Of(
                Trial(LoadScenario.Steady),
                TrialResults.Read(folder.FullName),
                OneEuroEach
            );

            // Latencies 0 to 100 ms, one of each; 10 of the 101 failed.
            measures.Service.Should().Be(new Service(50, 95, 99, 10 / 101.0));
            measures.CoreSecondsPerThousand.Should().BeApproximately(5 / 0.101, 1e-9);
            measures.EurPerMonth.Should().BeApproximately(0.5 + (100 / 1024.0), 1e-9);
            measures.Bookings.Should().Be(2); // The one before the window does not count.
            measures.UnfinishedBookings.Should().Be(1);
            measures.StageStartSeconds.Should().Be(12.5);
            measures.Operations.Keys.Should().Equal("O1");
            measures.P95BookingMilliseconds.Should().Be(double.PositiveInfinity);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [Fact]
    public void Service_UnservedRequests_CountAsFailedWithoutAnAnswer()
    {
        var requests = InventedTrial.Requests(Operation.O1, 0, 9, succeed: true); // 90 requests

        Service
            .Of(requests, 10)
            .Should()
            .Be(new Service(10, double.PositiveInfinity, double.PositiveInfinity, 0.1));
    }

    [Fact]
    public void MaxThroughput_IsTheHighestStepWithinTheSlo()
    {
        // The second step is too slow, the fourth leaves requests unserved.
        var results = InventedTrial.With(
            [
                .. Step("step-01", 10),
                .. Step("step-02", 101),
                .. Step("step-03", 100),
                .. Step("step-04", 10),
            ],
            unserved: [new UnservedIterations(InventedTrial.Start, "step-04", 10)],
            rates: new Dictionary<string, double>
            {
                ["step-01"] = 50,
                ["step-02"] = 100,
                ["step-03"] = 150,
                ["step-04"] = 200,
            }
        );

        TrialMeasures
            .Of(Trial(LoadScenario.Capacity), results, OneEuroEach)
            .MaxThroughput.Should()
            .Be(150);
    }

    [Fact]
    public void Cost_CountsTheSystemUnderTestOnly_AndTheSecondReplicaApart()
    {
        var results = InventedTrial.With(
            InventedTrial.Requests(Operation.O1, 0, 10, succeed: true),
            containers:
            [
                InventedTrial.Use("waybill-s2-tracking-1", "tracking", 1, 0),
                InventedTrial.Use("waybill-s2-tracking-2", "tracking", 0.5, 512),
                InventedTrial.Use("waybill-s2-rabbitmq-1", "rabbitmq", 0.25, 1024),
                InventedTrial.Use("waybill-s2-prometheus-1", "prometheus", 3, 1024),
                InventedTrial.Use("waybill-k6", "", 4, 1024),
            ]
        );

        var measures = TrialMeasures.Of(
            Trial(LoadScenario.Scalability) with
            {
                Stage = "s2",
                Replicas = 2,
            },
            results,
            OneEuroEach
        );

        measures.EurPerMonth.Should().BeApproximately(1.75 + 1.5, 1e-9);
        measures.AddedReplicaEurPerMonth.Should().BeApproximately(0.5 + 0.5, 1e-9);
    }

    private static IEnumerable<TrialRequest> Step(string phase, double milliseconds) =>
        InventedTrial
            .Requests(Operation.O1, 0, 10, succeed: true)
            .Select(request => request with { Phase = phase, Milliseconds = milliseconds });

    private static CampaignTrial Trial(LoadScenario scenario) =>
        new()
        {
            Number = 1,
            Round = 1,
            Cell = "cell",
            Stage = "s0",
            Scenario = scenario,
            Rate = 10,
            Replicas = 1,
        };
}
