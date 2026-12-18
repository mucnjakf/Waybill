using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Waybill.BuildingBlocks.Infrastructure.Persistence;
using Waybill.Pricing.Domain;

namespace Waybill.Pricing.Infrastructure.Persistence;

internal sealed class TariffConfiguration : IEntityTypeConfiguration<Tariff>
{
    public void Configure(EntityTypeBuilder<Tariff> builder)
    {
        builder.ToTable("tariffs");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedNever();
        builder.Property(t => t.MinWeightKg).HasPrecision(6, 3);
        builder.Property(t => t.MaxWeightKg).HasPrecision(6, 3);
        builder.ComplexProperty(t => t.Price, MoneyMapping.Configure);
    }
}
