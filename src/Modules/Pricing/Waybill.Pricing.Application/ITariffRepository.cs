using Waybill.Pricing.Domain;

namespace Waybill.Pricing.Application;

public interface ITariffRepository
{
    Task<IReadOnlyList<Tariff>> ListAsync(CancellationToken cancellationToken);
}
