using Microsoft.EntityFrameworkCore;
using Waybill.Application.Pricing;
using Waybill.Domain.Pricing;

namespace Waybill.Infrastructure.Pricing.Persistence;

internal sealed class TariffRepository(PricingDbContext dbContext) : ITariffRepository
{
    public async Task<IReadOnlyList<Tariff>> ListAsync(CancellationToken cancellationToken) =>
        await dbContext.Tariffs.AsNoTracking().OrderBy(t => t.Id).ToListAsync(cancellationToken);
}
