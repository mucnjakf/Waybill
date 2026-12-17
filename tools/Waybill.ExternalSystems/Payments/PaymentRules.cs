namespace Waybill.ExternalSystems.Payments;

/// <summary>When the simulated payment provider declines: above a configured amount.</summary>
public sealed class PaymentRules
{
    public const string Section = "ExternalSystems:payments";

    public decimal DeclineAboveAmount { get; init; } = 1_000m;

    public string DeclineReason { get; init; } = "The amount exceeds the card limit.";
}
