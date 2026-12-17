using Waybill.Domain.Pricing;

namespace Waybill.Application.Pricing;

public interface ITariffRepository
{
    Task<IReadOnlyList<Tariff>> ListAsync(CancellationToken cancellationToken);
}
