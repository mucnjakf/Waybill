using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Waybill.Delivery.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261219233404_AddDeliveryAreaToDeliveryJobs : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "delivery_area",
            schema: "delivery",
            table: "delivery_jobs",
            type: "integer",
            nullable: true
        );
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "delivery_area",
            schema: "delivery",
            table: "delivery_jobs"
        );
    }
}
