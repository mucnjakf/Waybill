using System.Globalization;

namespace Waybill.Harness;

/// <summary>The phases of one trial, from the scenario and its rate, and whether the pools hold enough identifiers for it.</summary>
public sealed record LoadPlan
{
    /// <summary>The capacity ramp: ten steps from 0.5 to 2.0 × L_max (preregistration §5.3).</summary>
    private const int RampSteps = 10;

    private const double RampFrom = 0.5;

    private const double RampTo = 2.0;

    /// <summary>
    /// A request still unanswered after this long counts as failed. Far above the SLO's 100 ms, so it decides nothing, but it bounds the
    /// virtual users k6 needs when the system falls behind.
    /// </summary>
    public const int RequestTimeoutSeconds = 10;

    /// <summary>
    /// Virtual users ready from the start: enough for the phase's rate at 500 ms per request. With fewer, the first second of a
    /// trial, when the system is cold, drops iterations while k6 starts more (seen at 100 ms on the laptop, 21 Dec).
    /// </summary>
    private const double ReadySecondsPerRequest = 0.5;

    private LoadPlan(
        LoadScenario scenario,
        double rate,
        Mix mix,
        IReadOnlyList<LoadPhase> phases,
        FaultPlan? fault = null
    )
    {
        Scenario = scenario;
        Rate = rate;
        Mix = mix;
        Phases = phases;
        Fault = fault;
    }

    public LoadScenario Scenario { get; }

    /// <summary>The constant rate of a steady trial, or L_max for a ramp, in requests per second.</summary>
    public double Rate { get; }

    public Mix Mix { get; }

    public IReadOnlyList<LoadPhase> Phases { get; }

    /// <summary>The fault the trial injects, if it is one of the fault scenarios.</summary>
    public FaultPlan? Fault { get; }

    public long Planned => Phases.Sum(phase => phase.Planned);

    /// <summary>The positions of the sequence the trial may use, which is what the pools must supply.</summary>
    public long Positions => Phases.Sum(phase => phase.Positions);

    public static LoadPlan For(LoadScenario scenario, double rate, LoadTimes times) =>
        scenario switch
        {
            LoadScenario.Steady => new(
                scenario,
                rate,
                Mix.Steady,
                Sequence([
                    ("warmup", rate, times.Warmup, false),
                    ("measure", rate, times.Measure, true),
                ])
            ),
            LoadScenario.Capacity => new(scenario, rate, Mix.Steady, Ramp(rate, times)),
            LoadScenario.Scalability => new(scenario, rate, Mix.TrackingHeavy, Ramp(rate, times)),
            _ => throw new ArgumentOutOfRangeException(nameof(scenario), scenario, null),
        };

    /// <summary>The same steady trial with a fault in its measured window (preregistration §5.3: the fault scenarios run at L2).</summary>
    public LoadPlan WithFault(Fault fault) =>
        Scenario == LoadScenario.Steady
            ? new(
                Scenario,
                Rate,
                Mix,
                Phases,
                FaultPlan.In(fault, Phases.Single(phase => phase.Measured))
            )
            : throw new InvalidOperationException("Only a steady trial has a fault.");

    /// <summary>
    /// Virtual users k6 starts a phase with. A fault trial starts with all it may need: when the requests stall during a crash, k6
    /// cannot start new ones fast enough and drops iterations although it is far from its limit (laptop, 21 Dec: 97 of 3,500 in FS3).
    /// </summary>
    public int ReadyUsersOf(LoadPhase phase) => Fault is null ? Ready(phase) : MostUsers(phase);

    /// <summary>The most virtual users a phase may have: one per request in flight, if every request ran into the timeout.</summary>
    public static int MostUsers(LoadPhase phase) =>
        Math.Max(Ready(phase), (int)Math.Ceiling(phase.PerSecond * RequestTimeoutSeconds));

    private static int Ready(LoadPhase phase) =>
        (int)Math.Ceiling(phase.PerSecond * ReadySecondsPerRequest) + 2;

    /// <summary>Memory of one k6 virtual user with this script, and of k6 itself (laptop, 21 Dec: 500 users in 464 MiB).</summary>
    private const int MiBPerUser = 1;

    private const int K6MiB = 100;

    /// <summary>What the load generator's memory cannot hold: the virtual users k6 starts with, in the phase that starts the most.</summary>
    public IReadOnlyList<string> ProblemsWithMemory(int loadMemoryMiB)
    {
        var users = Phases.Max(ReadyUsersOf);
        var needed = K6MiB + (users * MiBPerUser);
        return needed <= loadMemoryMiB
            ? []
            :
            [
                $"k6 starts {users} virtual users, about {needed} MiB, but the load generator has {loadMemoryMiB} MiB.",
            ];
    }

    /// <summary>What the pools cannot supply: each identifier that changes state is used only once.</summary>
    public IReadOnlyList<string> ProblemsWith(PoolRecord pools)
    {
        List<string> problems = [];
        var pickups = Mix.MostOf(Operation.O9, Positions);
        var cancellations = Mix.MostOf(Operation.O4, Positions);
        var awaiting = pools.Rows[Pool.AwaitingPickup];
        if (pickups + cancellations > awaiting)
        {
            problems.Add(
                $"The trial may confirm {pickups} pickups and cancel {cancellations} shipments, but {awaiting} await pickup."
            );
        }

        var attempts = Mix.MostOf(Operation.O10, Positions);
        if (attempts > pools.Rows[Pool.InTransit])
        {
            problems.Add(
                $"The trial may record {attempts} delivery attempts, but {pools.Rows[Pool.InTransit]} shipments are in transit."
            );
        }

        var bookings = Mix.MostOf(Operation.O3, Positions);
        var perSlot = (bookings + pools.FewestSlotsInAnArea - 1) / pools.FewestSlotsInAnArea;
        if (perSlot > pools.FewestFreePlaces)
        {
            problems.Add(
                $"The trial may book {perSlot} shipments into one slot, but a slot may have only {pools.FewestFreePlaces} free places."
            );
        }

        return problems;
    }

    private static List<LoadPhase> Ramp(double lmax, LoadTimes times)
    {
        List<(string, double, int, bool)> phases =
        [
            ("warmup", RampFrom * lmax, times.Warmup, false),
        ];
        for (var step = 0; step < RampSteps; step++)
        {
            var factor = RampFrom + ((RampTo - RampFrom) * step / (RampSteps - 1));
            phases.Add(
                (
                    string.Create(CultureInfo.InvariantCulture, $"step-{step + 1:00}"),
                    factor * lmax,
                    times.Step,
                    true
                )
            );
        }

        return Sequence(phases);
    }

    private static List<LoadPhase> Sequence(
        IEnumerable<(string Name, double Rate, int Seconds, bool Measured)> phases
    )
    {
        List<LoadPhase> sequence = [];
        var start = 0;
        long offset = 0;
        foreach (var (name, rate, seconds, measured) in phases)
        {
            var phase = new LoadPhase
            {
                Name = name,
                PerMinute = (int)Math.Round(rate * 60),
                StartSeconds = start,
                Seconds = seconds,
                Measured = measured,
                Offset = offset,
            };
            sequence.Add(phase);
            start += seconds;
            offset += phase.Positions;
        }

        return sequence;
    }
}
