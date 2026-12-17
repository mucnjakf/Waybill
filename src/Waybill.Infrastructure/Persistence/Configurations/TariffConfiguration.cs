using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Waybill.Domain.Pricing;

namespace Waybill.Infrastructure.Persistence.Configurations;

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
