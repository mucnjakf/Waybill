using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Waybill.Shipments.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261220001110_AddLockerToShipments : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "locker_id",
            schema: "shipments",
            table: "shipments",
            type: "text",
            nullable: true
        );

        migrationBuilder.AddColumn<string>(
            name: "locker_id",
            schema: "shipments",
            table: "booking_sagas",
            type: "text",
            nullable: true
        );
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "locker_id", schema: "shipments", table: "shipments");

        migrationBuilder.DropColumn(name: "locker_id", schema: "shipments", table: "booking_sagas");
    }
}
