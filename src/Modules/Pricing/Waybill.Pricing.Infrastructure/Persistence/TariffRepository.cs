using Microsoft.EntityFrameworkCore;
using Waybill.Pricing.Application;
using Waybill.Pricing.Domain;

namespace Waybill.Pricing.Infrastructure.Persistence;

internal sealed class TariffRepository(PricingDbContext dbContext) : ITariffRepository
{
    public async Task<IReadOnlyList<Tariff>> ListAsync(CancellationToken cancellationToken) =>
        await dbContext.Tariffs.AsNoTracking().OrderBy(t => t.Id).ToListAsync(cancellationToken);
}
