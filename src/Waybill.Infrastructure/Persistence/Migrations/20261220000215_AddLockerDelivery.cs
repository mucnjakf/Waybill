using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Waybill.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261220000215_AddLockerDelivery : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "locker_id",
            schema: "waybill",
            table: "shipments",
            type: "text",
            nullable: true
        );

        migrationBuilder.AddColumn<string>(
            name: "pickup_code",
            schema: "waybill",
            table: "notifications",
            type: "text",
            nullable: true
        );

        migrationBuilder.AddColumn<string>(
            name: "locker_id",
            schema: "waybill",
            table: "delivery_jobs",
            type: "text",
            nullable: true
        );

        migrationBuilder.AddColumn<string>(
            name: "pickup_code",
            schema: "waybill",
            table: "delivery_jobs",
            type: "text",
            nullable: true
        );
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "locker_id", schema: "waybill", table: "shipments");

        migrationBuilder.DropColumn(name: "pickup_code", schema: "waybill", table: "notifications");

        migrationBuilder.DropColumn(name: "locker_id", schema: "waybill", table: "delivery_jobs");

        migrationBuilder.DropColumn(name: "pickup_code", schema: "waybill", table: "delivery_jobs");
    }
}
