using ScottPlot;

namespace Waybill.Analysis;

/// <summary>How a stage looks in every figure: the same colour always, and a shape of its own for print in grey.</summary>
/// <remarks>The three colours were checked for colour blindness as a set.</remarks>
public sealed record StageStyle(string Stage, string Name, Color Color, MarkerShape Shape)
{
    public static IReadOnlyList<StageStyle> All { get; } =
    [
        new("s0", "S0 monolith", Color.FromHex("#257de0"), MarkerShape.FilledCircle),
        new("s1", "S1 modular monolith", Color.FromHex("#f47230"), MarkerShape.FilledSquare),
        new("s2", "S2 microservices", Color.FromHex("#00b894"), MarkerShape.FilledTriangleUp),
    ];
}
