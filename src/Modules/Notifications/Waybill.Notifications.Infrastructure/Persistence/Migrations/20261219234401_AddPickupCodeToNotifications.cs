using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Waybill.Notifications.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261219234401_AddPickupCodeToNotifications : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "pickup_code",
            schema: "notifications",
            table: "notifications",
            type: "text",
            nullable: true
        );
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "pickup_code",
            schema: "notifications",
            table: "notifications"
        );
    }
}
