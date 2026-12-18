using Waybill.Pricing.Domain;

namespace Waybill.Pricing.Application;

/// <summary>O6: the complete tariff table.</summary>
public sealed class ListTariffs(ITariffRepository tariffs)
{
    public Task<IReadOnlyList<Tariff>> ExecuteAsync(CancellationToken cancellationToken) =>
        tariffs.ListAsync(cancellationToken);
}
