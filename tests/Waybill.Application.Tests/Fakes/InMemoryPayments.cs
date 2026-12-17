using Waybill.Application.Billing;
using Waybill.Domain.Billing;
using Waybill.Domain.Common;

namespace Waybill.Application.Tests.Fakes;

internal sealed class InMemoryPayments : IPaymentRepository
{
    private readonly List<Payment> _payments = [];

    public IReadOnlyList<Payment> All => _payments;

    public Task<Payment?> FindByShipmentAsync(
        ShipmentId shipmentId,
        CancellationToken cancellationToken
    ) => Task.FromResult(_payments.SingleOrDefault(p => p.ShipmentId == shipmentId));

    public void Add(Payment payment) => _payments.Add(payment);
}
