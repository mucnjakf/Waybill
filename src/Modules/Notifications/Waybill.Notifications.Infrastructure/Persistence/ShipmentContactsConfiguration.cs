using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Waybill.Notifications.Domain;

namespace Waybill.Notifications.Infrastructure.Persistence;

internal sealed class ShipmentContactsConfiguration : IEntityTypeConfiguration<ShipmentContacts>
{
    public void Configure(EntityTypeBuilder<ShipmentContacts> builder)
    {
        builder.ToTable("shipment_contacts");
        builder.HasKey(c => c.ShipmentId);
        builder.Property(c => c.ShipmentId).ValueGeneratedNever();
    }
}
