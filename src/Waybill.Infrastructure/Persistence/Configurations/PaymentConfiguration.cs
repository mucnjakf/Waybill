using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Waybill.BuildingBlocks.Infrastructure.Persistence;
using Waybill.Domain.Billing;
using Waybill.Domain.Shipments;

namespace Waybill.Infrastructure.Persistence.Configurations;

internal sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("payments");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder.HasIndex(p => p.ShipmentId).IsUnique();
        builder.Ignore(p => p.DomainEvents);
        builder.ComplexProperty(
            p => p.Amount,
            amount =>
            {
                MoneyMapping.Configure(amount);
                amount.Property(m => m.Amount).HasColumnName("amount");
                amount.Property(m => m.Currency).HasColumnName("currency");
            }
        );

        // One schema: the monolith keeps referential integrity across contexts.
        builder
            .HasOne<Shipment>()
            .WithOne()
            .HasForeignKey<Payment>(p => p.ShipmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
