using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Waybill.Domain.Shipments;

namespace Waybill.Infrastructure.Persistence.Configurations;

internal static class PartyMapping
{
    public static void Configure(ComplexPropertyBuilder<Party> party) =>
        party.ComplexProperty(p => p.Address);
}
