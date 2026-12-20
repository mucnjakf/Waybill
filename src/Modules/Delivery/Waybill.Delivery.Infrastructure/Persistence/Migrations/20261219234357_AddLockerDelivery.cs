using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Waybill.Delivery.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261219234357_AddLockerDelivery : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "locker_id",
            schema: "delivery",
            table: "delivery_jobs",
            type: "text",
            nullable: true
        );

        migrationBuilder.AddColumn<string>(
            name: "pickup_code",
            schema: "delivery",
            table: "delivery_jobs",
            type: "text",
            nullable: true
        );
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "locker_id", schema: "delivery", table: "delivery_jobs");

        migrationBuilder.DropColumn(
            name: "pickup_code",
            schema: "delivery",
            table: "delivery_jobs"
        );
    }
}
