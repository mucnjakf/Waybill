using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Waybill.BuildingBlocks.Infrastructure.Persistence;
using Waybill.Shipments.Domain;

namespace Waybill.Shipments.Infrastructure.Persistence.Configurations;

internal sealed class ShipmentConfiguration : IEntityTypeConfiguration<Shipment>
{
    public void Configure(EntityTypeBuilder<Shipment> builder)
    {
        builder.ToTable("shipments");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.HasIndex(s => s.TrackingNumber).IsUnique();
        builder.Ignore(s => s.DomainEvents);

        builder.ComplexProperty(s => s.Sender, PartyMapping.Configure);
        builder.ComplexProperty(s => s.Recipient, PartyMapping.Configure);
        builder.ComplexProperty(s => s.Price, MoneyMapping.Configure);
        // The aggregate exposes a read-only list; EF Core maps the list behind it.
        builder.Ignore(s => s.Parcels);
        builder.ComplexCollection<List<Parcel>, Parcel>("_parcels", parcels =>
            parcels.ToJson("parcels")
        );
    }
}
