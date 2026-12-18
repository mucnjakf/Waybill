using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Waybill.Shipments.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261218225859_AddBookingSagas : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "booking_sagas",
            schema: "shipments",
            columns: table => new
            {
                shipment_id = table.Column<Guid>(type: "uuid", nullable: false),
                tracking_number = table.Column<string>(type: "text", nullable: false),
                pickup_slot_id = table.Column<Guid>(type: "uuid", nullable: false),
                version = table.Column<int>(type: "integer", nullable: false),
                last_modified = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_booking_sagas", x => x.shipment_id);
            }
        );
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "booking_sagas", schema: "shipments");
    }
}
