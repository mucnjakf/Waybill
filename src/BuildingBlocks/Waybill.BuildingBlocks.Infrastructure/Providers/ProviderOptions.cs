using System.ComponentModel.DataAnnotations;

namespace Waybill.BuildingBlocks.Infrastructure.Providers;

/// <summary>
/// Where an external provider or another service is reached. Each has its own address, so that fault
/// injection can put a proxy in front of one without touching the others.
/// </summary>
public sealed class ProviderOptions
{
    [Required]
    public Uri? BaseAddress { get; init; }
}
