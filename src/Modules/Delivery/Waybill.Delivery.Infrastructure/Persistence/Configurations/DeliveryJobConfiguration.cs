using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Waybill.Delivery.Domain;

namespace Waybill.Delivery.Infrastructure.Persistence.Configurations;

internal sealed class DeliveryJobConfiguration : IEntityTypeConfiguration<DeliveryJob>
{
    public void Configure(EntityTypeBuilder<DeliveryJob> builder)
    {
        builder.ToTable("delivery_jobs");
        builder.HasKey(j => j.Id);
        builder.Property(j => j.Id).ValueGeneratedNever();
        builder.HasIndex(j => j.ShipmentId).IsUnique();
        builder.Ignore(j => j.DomainEvents);
        // The aggregate exposes a read-only list; EF Core maps the list behind it.
        builder.Ignore(j => j.Attempts);
        builder.ComplexCollection<List<DeliveryAttempt>, DeliveryAttempt>("_attempts", attempts =>
            attempts.ToJson("attempts")
        );

        builder
            .HasOne<PickupSlot>()
            .WithMany()
            .HasForeignKey(j => j.PickupSlotId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
