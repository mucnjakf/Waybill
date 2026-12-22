using System.Text.Json;

namespace Waybill.Analysis;

/// <summary>A published price list for running containers, as it was on a day (preregistration §4).</summary>
public sealed record PriceList
{
    private const double HoursPerMonth = 730;

    /// <summary>Where the prices were read.</summary>
    public required string Source { get; init; }

    public required DateOnly Date { get; init; }

    public required double EurPerVcpuSecond { get; init; }

    public required double EurPerGibSecond { get; init; }

    public static PriceList Read(string file) =>
        JsonSerializer.Deserialize<PriceList>(File.ReadAllText(file), JsonSerializerOptions.Web)
        ?? throw new InvalidDataException($"{file} is empty.");

    /// <summary>The cost of a month at a constant use of CPU and memory.</summary>
    public double EurPerMonth(double cores, double memoryMiB) =>
        ((cores * EurPerVcpuSecond) + (memoryMiB / 1024 * EurPerGibSecond)) * HoursPerMonth * 3600;
}
