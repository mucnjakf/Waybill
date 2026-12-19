namespace Waybill.Domain.Common;

/// <summary>How fast a shipment is delivered; determines the tariff.</summary>
public enum ServiceLevel
{
    Economy,
    Standard,
    Express,
}
