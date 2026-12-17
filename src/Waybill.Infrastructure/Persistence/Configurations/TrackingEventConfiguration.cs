using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Waybill.Domain.Shipments;
using Waybill.Domain.Tracking;

namespace Waybill.Infrastructure.Persistence.Configurations;

internal sealed class TrackingEventConfiguration : IEntityTypeConfiguration<TrackingEvent>
{
    public void Configure(EntityTypeBuilder<TrackingEvent> builder)
    {
        builder.ToTable("tracking_events");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();

        // O1, the hot path: the timeline of one tracking number, in order.
        builder.HasIndex(e => new { e.TrackingNumber, e.OccurredAt });

        builder
            .HasOne<Shipment>()
            .WithMany()
            .HasForeignKey(e => e.ShipmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
