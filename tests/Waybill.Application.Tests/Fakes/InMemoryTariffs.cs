using Waybill.Application.Pricing;
using Waybill.Domain.Pricing;

namespace Waybill.Application.Tests.Fakes;

internal sealed class InMemoryTariffs : ITariffRepository
{
    private readonly IReadOnlyList<Tariff> _tariffs = TariffCatalog.Default();

    public Task<IReadOnlyList<Tariff>> ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult(_tariffs);
}
