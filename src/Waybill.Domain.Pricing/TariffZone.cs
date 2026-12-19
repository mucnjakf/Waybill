namespace Waybill.Domain.Pricing;

/// <summary>How far a parcel travels; together with the service level and weight it selects the tariff.</summary>
public enum TariffZone
{
    /// <summary>Within the same postal region.</summary>
    Local,

    /// <summary>Between postal regions at most two apart.</summary>
    Regional,

    /// <summary>Between distant postal regions of the same country.</summary>
    National,

    /// <summary>Between countries.</summary>
    International,
}
