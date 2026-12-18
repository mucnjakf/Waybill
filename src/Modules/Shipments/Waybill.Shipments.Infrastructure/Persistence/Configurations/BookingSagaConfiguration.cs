using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Waybill.Shipments.Application;

namespace Waybill.Shipments.Infrastructure.Persistence.Configurations;

/// <summary>
/// The bookings in progress, one row each; a row is deleted when its booking ends. An old
/// <c>last_modified</c> shows a booking that is stuck.
/// </summary>
internal sealed class BookingSagaConfiguration : IEntityTypeConfiguration<BookingSaga>
{
    public void Configure(EntityTypeBuilder<BookingSaga> builder)
    {
        builder.ToTable("booking_sagas");
        builder.HasKey(saga => saga.Id);
        builder.Property(saga => saga.Id).HasColumnName("shipment_id").ValueGeneratedNever();
        builder.Property(saga => saga.Version).IsConcurrencyToken();
        // Completed sagas are deleted, not kept, and this one has neither timeouts nor child sagas.
        builder.Ignore(saga => saga.CompletedAt);
        builder.Ignore(saga => saga.LatestTimeoutIds);
        builder.Ignore(saga => saga.SagaLinks);
    }
}
