using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Waybill.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261219224204_DropNotifications : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "notifications", schema: "waybill");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "notifications",
            schema: "waybill",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                channel = table.Column<string>(type: "text", nullable: false),
                created_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
                error = table.Column<string>(type: "text", nullable: true),
                provider_message_id = table.Column<string>(type: "text", nullable: true),
                recipient = table.Column<string>(type: "text", nullable: false),
                shipment_id = table.Column<Guid>(type: "uuid", nullable: false),
                status = table.Column<string>(type: "text", nullable: false),
                template = table.Column<string>(type: "text", nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_notifications", x => x.id);
                table.ForeignKey(
                    name: "fk_notifications_shipments_shipment_id",
                    column: x => x.shipment_id,
                    principalSchema: "waybill",
                    principalTable: "shipments",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict
                );
            }
        );

        migrationBuilder.CreateIndex(
            name: "ix_notifications_shipment_id",
            schema: "waybill",
            table: "notifications",
            column: "shipment_id"
        );
    }
}
