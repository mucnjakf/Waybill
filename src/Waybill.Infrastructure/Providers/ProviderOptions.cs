using System.ComponentModel.DataAnnotations;

namespace Waybill.Infrastructure.Providers;

/// <summary>
/// Where an external provider is reached. Each provider has its own address, so that fault injection
/// can put a proxy in front of one provider without touching the other.
/// </summary>
public sealed class ProviderOptions
{
    public const string PaymentProvider = "Waybill:PaymentProvider";

    public const string NotificationProvider = "Waybill:NotificationProvider";

    [Required]
    public Uri? BaseAddress { get; init; }
}
