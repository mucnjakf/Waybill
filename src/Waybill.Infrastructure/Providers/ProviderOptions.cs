using System.ComponentModel.DataAnnotations;

namespace Waybill.Infrastructure.Providers;

/// <summary>
/// Where an external provider or the Pricing service is reached. Each has its own address, so that
/// fault injection can put a proxy in front of one without touching the others.
/// </summary>
public sealed class ProviderOptions
{
    public const string PaymentProvider = "Waybill:PaymentProvider";

    public const string NotificationProvider = "Waybill:NotificationProvider";

    public const string Pricing = "Waybill:Pricing";

    [Required]
    public Uri? BaseAddress { get; init; }
}
