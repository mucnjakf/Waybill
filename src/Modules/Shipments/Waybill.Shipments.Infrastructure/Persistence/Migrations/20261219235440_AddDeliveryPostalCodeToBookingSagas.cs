using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Waybill.Shipments.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261219235440_AddDeliveryPostalCodeToBookingSagas : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "delivery_postal_code",
            schema: "shipments",
            table: "booking_sagas",
            type: "text",
            nullable: true
        );
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "delivery_postal_code",
            schema: "shipments",
            table: "booking_sagas"
        );
    }
}
