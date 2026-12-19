using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Waybill.Infrastructure.Notifications.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261219222930_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(name: "notifications");

        migrationBuilder.CreateTable(
            name: "notifications",
            schema: "notifications",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                shipment_id = table.Column<Guid>(type: "uuid", nullable: false),
                channel = table.Column<string>(type: "text", nullable: false),
                recipient = table.Column<string>(type: "text", nullable: false),
                template = table.Column<string>(type: "text", nullable: false),
                status = table.Column<string>(type: "text", nullable: false),
                created_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
                provider_message_id = table.Column<string>(type: "text", nullable: true),
                error = table.Column<string>(type: "text", nullable: true),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_notifications", x => x.id);
            }
        );

        migrationBuilder.CreateTable(
            name: "shipment_contacts",
            schema: "notifications",
            columns: table => new
            {
                shipment_id = table.Column<Guid>(type: "uuid", nullable: false),
                sender_email = table.Column<string>(type: "text", nullable: false),
                recipient_email = table.Column<string>(type: "text", nullable: false),
                recipient_phone = table.Column<string>(type: "text", nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_shipment_contacts", x => x.shipment_id);
            }
        );

        migrationBuilder.CreateIndex(
            name: "ix_notifications_shipment_id",
            schema: "notifications",
            table: "notifications",
            column: "shipment_id"
        );
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "notifications", schema: "notifications");

        migrationBuilder.DropTable(name: "shipment_contacts", schema: "notifications");
    }
}
