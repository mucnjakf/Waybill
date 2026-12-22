namespace Waybill.Harness;

/// <summary>One of the eight extractions whose cut-over is replayed (preregistration §7.1, §7.4, §7.5), from its start tag to its end tag.</summary>
public sealed record Extraction
{
    public required string Name { get; init; }

    /// <summary>What the cut-over script calls the module.</summary>
    public required string Module { get; init; }

    /// <summary>The registered start tag.</summary>
    public required string Start { get; init; }

    /// <summary>
    /// The version that runs before the cut-over: the end tag of the extraction before it, so that no version is built twice. It must
    /// be the same commit as the start tag, which the prepare command checks.
    /// </summary>
    public required string From { get; init; }

    /// <summary>The version it is replaced by, whose cut-over script is used.</summary>
    public required string To { get; init; }

    /// <summary>The databases the data generator of the start tag fills, by the name of their connection string.</summary>
    public required IReadOnlyList<string> SeedDatabases { get; init; }

    /// <summary>The affected operations: those of the module (preregistration §3.2). The probes take them in turn.</summary>
    public required IReadOnlyList<string> Operations { get; init; }

    /// <summary>A script of the harness, in its folder cut-over, for the one end tag that has none.</summary>
    public string? OwnScript { get; init; }

    /// <summary>In the order they were made: step 2, then the control path.</summary>
    public static IReadOnlyList<Extraction> All { get; } =
    [
        Step2("notifications", "s2-notifications-start", ["waybill"], ["O11"]),
        Step2("tracking", "s2-notifications-end", ["waybill", "notifications"], ["O1"]),
        Step2("pricing", "s2-tracking-end", ["waybill", "notifications", "tracking"], ["O5", "O6"]),
        Step2(
            "billing",
            "s2-pricing-end",
            ["waybill", "notifications", "tracking", "pricing"],
            ["O7"]
        ),
        Step2(
            "delivery",
            "s2-billing-end",
            ["waybill", "notifications", "tracking", "pricing", "billing"],
            ["O8", "O9", "O10"]
        ),
        Step2(
            "shipments",
            "s2-delivery-end",
            ["waybill", "notifications", "tracking", "pricing", "billing", "delivery"],
            ["O2", "O3", "O4"]
        ),
        FromS0("pricing", ["O5", "O6"]) with
        {
            OwnScript = "pricing-from-s0.sh",
        },
        FromS0("notifications", ["O11"]),
    ];

    /// <summary>Every version that takes part, once; an extraction usually starts where the one before it ended.</summary>
    public static IReadOnlyList<string> Versions(IReadOnlyList<Extraction> extractions) =>
        [
            .. extractions
                .SelectMany(extraction => new[] { extraction.From, extraction.To })
                .Distinct(),
        ];

    private static Extraction Step2(
        string module,
        string from,
        IReadOnlyList<string> seedDatabases,
        IReadOnlyList<string> operations
    ) =>
        new()
        {
            Name = $"s2-{module}",
            Module = module,
            Start = $"s2-{module}-start",
            From = from,
            To = $"s2-{module}-end",
            SeedDatabases = seedDatabases,
            Operations = operations,
        };

    private static Extraction FromS0(string module, IReadOnlyList<string> operations) =>
        new()
        {
            Name = $"control-{module}",
            Module = module,
            Start = Stage.S0.Tag,
            From = Stage.S0.Tag,
            To = $"control-{module}-end",
            SeedDatabases = Stage.S0.SeedDatabases,
            Operations = operations,
        };
}
