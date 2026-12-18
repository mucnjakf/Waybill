using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Waybill.Delivery.Domain;

namespace Waybill.Delivery.Infrastructure.Persistence.Configurations;

internal sealed class PickupSlotConfiguration : IEntityTypeConfiguration<PickupSlot>
{
    public const string Table = "pickup_slots";

    public void Configure(EntityTypeBuilder<PickupSlot> builder)
    {
        builder.ToTable(Table, table =>
            table.HasCheckConstraint(
                "ck_pickup_slots_reserved_within_capacity",
                "reserved >= 0 AND reserved <= capacity"
            )
        );
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder
            .HasIndex(s => new
            {
                s.Area,
                s.Date,
                s.WindowStart,
            })
            .IsUnique();

        // Read-only in the domain; storage maintains it with atomic updates (PickupSlotRepository).
        builder.Property(s => s.Reserved);
        builder.Ignore(s => s.Available);
    }
}
