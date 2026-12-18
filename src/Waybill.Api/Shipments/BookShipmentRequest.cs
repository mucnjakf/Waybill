using Waybill.Api.Common;
using Waybill.Application.Shipments;
using Waybill.BuildingBlocks.Api;
using Waybill.SharedKernel;

namespace Waybill.Api.Shipments;

public sealed record BookShipmentRequest(
    PartyDto Sender,
    PartyDto Recipient,
    IReadOnlyList<ParcelDto> Parcels,
    ServiceLevel ServiceLevel,
    Guid PickupSlotId
)
{
    internal BookShipmentCommand? ToCommand(RequestErrors errors)
    {
        var sender = Sender.ToParty("sender", errors);
        var recipient = Recipient.ToParty("recipient", errors);
        var parcels = ParcelDto.ToParcels(Parcels, "parcels", errors);
        return (sender, recipient, parcels) is ({ } s, { } r, { } p)
            ? new BookShipmentCommand
            {
                Sender = s,
                Recipient = r,
                Parcels = p,
                ServiceLevel = ServiceLevel,
                PickupSlotId = Delivery.Contracts.PickupSlotId.From(PickupSlotId),
            }
            : null;
    }
}
