namespace Waybill.Delivery.Application;

/// <summary>A pickup was reserved; <paramref name="Sequence"/> is its 1-based position in the slot.</summary>
public sealed record SlotReserved(int Sequence);
