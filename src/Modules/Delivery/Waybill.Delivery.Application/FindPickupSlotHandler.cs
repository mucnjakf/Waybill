using Waybill.Delivery.Contracts;
using Waybill.Delivery.Domain;
using Waybill.SharedKernel;

namespace Waybill.Delivery.Application;

/// <summary>Answers another module's <see cref="FindPickupSlot"/> request; nothing is saved.</summary>
public sealed class FindPickupSlotHandler(PickupScheduler pickupScheduler)
{
    public async Task<Result<PickupSlotFound>> HandleAsync(
        FindPickupSlot request,
        CancellationToken cancellationToken
    ) =>
        await pickupScheduler.FindSlotAsync(
            request.PickupSlotId,
            request.PickupPostalCode,
            cancellationToken
        ) switch
        {
            PickupSlot pickupSlot => new PickupSlotFound(pickupSlot.Id),
            RuleViolation violation => violation,
        };
}
