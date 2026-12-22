using Waybill.Harness;

namespace Waybill.Analysis.Tests;

public sealed class FaultMeasuresTests
{
    private static readonly FaultRecord Crash = new()
    {
        Fault = "Fs3",
        ExitedAt = InventedTrial.At(20),
        RestartedAt = InventedTrial.At(21),
        HealthyAt = InventedTrial.At(30),
    };

    [Fact]
    public void UnaffectedSuccess_CountsOnlyUnaffectedOperationsDuringTheFault()
    {
        var results = InventedTrial.With(
            [
                .. InventedTrial.Requests(Operation.O5, 0, 20, succeed: false), // Before it.
                .. InventedTrial.Requests(Operation.O5, 20, 25, succeed: false),
                .. InventedTrial.Requests(Operation.O5, 25, 30, succeed: true),
                .. InventedTrial.Requests(Operation.O1, 20, 30, succeed: false), // Affected.
                .. InventedTrial.Requests(Operation.O5, 31, 40, succeed: false), // After it.
            ],
            Crash
        );

        FaultMeasures.UnaffectedSuccess(results, Fault.Fs3).Should().Be(0.5);
    }

    [Fact]
    public void UnaffectedSuccess_UnservedRequests_CountByTheirShareOfTheMix()
    {
        // O3, O5, O9 and O10 are 29 % of the mix: 29 of the 100 unserved, against 100 served.
        var results = InventedTrial.With(
            InventedTrial.Requests(Operation.O5, 20, 30, succeed: true),
            Crash,
            unserved:
            [
                new UnservedIterations(InventedTrial.Start + 22_000, "measure", 100),
                new UnservedIterations(InventedTrial.Start + 50_000, "measure", 100),
            ]
        );

        FaultMeasures
            .UnaffectedSuccess(results, Fault.Fs3)
            .Should()
            .BeApproximately(100 / 129.0, 1e-9);
    }

    [Fact]
    public void Recovery_OfACrash_IsFromTheRestartToTheFirstGoodStretch()
    {
        var results = InventedTrial.With(
            [
                .. InventedTrial.Requests(Operation.O1, 0, 20, succeed: true),
                .. InventedTrial.Requests(Operation.O1, 20, 28, succeed: false),
                .. InventedTrial.Requests(Operation.O1, 28, 100, succeed: true),
            ],
            Crash
        );

        FaultMeasures.RecoverySeconds(results, Fault.Fs3).Should().Be(7);
    }

    [Fact]
    public void Recovery_OfAPaymentOutage_IsJudgedByTheBookings()
    {
        var outage = new FaultRecord
        {
            Fault = "Fs1",
            InjectedAt = InventedTrial.At(10),
            RemovedAt = InventedTrial.At(20),
        };
        var bookings = Enumerable
            .Range(0, 90)
            .Select(second => new TrialBooking(
                second is >= 10 and < 23 ? "Rejected" : "Confirmed",
                InventedTrial.At(second),
                InventedTrial.At(second + 1)
            ))
            .ToList();
        var results = InventedTrial.With([], outage, bookings: bookings);

        FaultMeasures.RecoverySeconds(results, Fault.Fs1).Should().Be(3);
    }

    [Fact]
    public void Recovery_Never_IsUnbounded()
    {
        var results = InventedTrial.With(
            InventedTrial.Requests(Operation.O1, 0, 100, succeed: false),
            Crash
        );

        FaultMeasures.RecoverySeconds(results, Fault.Fs3).Should().Be(double.PositiveInfinity);
    }
}
