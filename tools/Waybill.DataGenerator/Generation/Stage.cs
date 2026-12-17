namespace Waybill.DataGenerator.Generation;

/// <summary>How far a generated shipment has come when the data set's history ends.</summary>
public enum Stage
{
    AwaitingPickup,
    InTransit,
    Delivered,
    Cancelled,
}
