using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Waybill.Domain.Notifications;
using Waybill.Domain.Shipments;

namespace Waybill.Infrastructure.Persistence.Configurations;

internal sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("notifications");
        builder.HasKey(n => n.Id);
        builder.Property(n => n.Id).ValueGeneratedNever();
        builder.HasIndex(n => n.ShipmentId);

        builder
            .HasOne<Shipment>()
            .WithMany()
            .HasForeignKey(n => n.ShipmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
