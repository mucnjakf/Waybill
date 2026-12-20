using Waybill.BuildingBlocks.Api;
using Waybill.SharedKernel;
using Waybill.Shipments.Application;

namespace Waybill.Shipments.Api;

public sealed record BookShipmentRequest(
    PartyDto Sender,
    PartyDto Recipient,
    IReadOnlyList<ParcelDto> Parcels,
    ServiceLevel ServiceLevel,
    Guid PickupSlotId,
    string? LockerId = null
)
{
    internal BookShipmentCommand? ToCommand(RequestErrors errors)
    {
        var sender = Sender.ToParty("sender", errors);
        var recipient = Recipient.ToParty("recipient", errors);
        var parcels = ParcelDto.ToParcels(Parcels, "parcels", errors);
        var lockerId = LockerId is null
            ? null
            : errors.Valid("lockerId", SharedKernel.LockerId.Create(LockerId));
        return (sender, recipient, parcels) is ({ } s, { } r, { } p) && errors.IsEmpty
            ? new BookShipmentCommand
            {
                Sender = s,
                Recipient = r,
                Parcels = p,
                ServiceLevel = ServiceLevel,
                PickupSlotId = Delivery.Contracts.PickupSlotId.From(PickupSlotId),
                LockerId = lockerId,
            }
            : null;
    }
}
