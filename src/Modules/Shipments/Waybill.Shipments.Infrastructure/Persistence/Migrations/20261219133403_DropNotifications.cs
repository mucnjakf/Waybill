using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Waybill.Shipments.Infrastructure.Persistence.Migrations;

/// <summary>
/// Removes what is left of Notifications, which is now a service with a database of its own: in a
/// database of the modular monolith its schema, in a new one the table nobody took over.
/// </summary>
/// <remarks>
/// The rows are gone afterwards. <c>deploy/cut-over.sh</c> copies them to the service's database and
/// compares them before it starts the version with this migration.
/// </remarks>
public partial class _20261219133403_DropNotifications : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DROP TABLE IF EXISTS waybill.notifications;");
        migrationBuilder.Sql("DROP SCHEMA IF EXISTS notifications CASCADE;");
    }

    /// <summary>Creates the table again, without its rows, as the monolith handed it over.</summary>
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "notifications",
            schema: "waybill",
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
            constraints: table => table.PrimaryKey("pk_notifications", x => x.id)
        );
        migrationBuilder.CreateIndex(
            name: "ix_notifications_shipment_id",
            schema: "waybill",
            table: "notifications",
            column: "shipment_id"
        );
    }
}
