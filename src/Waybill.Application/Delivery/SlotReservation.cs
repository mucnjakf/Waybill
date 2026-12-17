namespace Waybill.Application.Delivery;

/// <summary>The outcome of trying to reserve a pickup in a slot.</summary>
public union SlotReservation(SlotReserved, SlotFull);
