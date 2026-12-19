using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Waybill.Shipments.Infrastructure.Persistence.Migrations;

/// <summary>
/// Removes what is left of Tracking, which is now a service with a database of its own: in a database
/// of an earlier version its schema, in a new one the table nobody took over.
/// </summary>
/// <remarks>
/// The rows are gone afterwards. <c>deploy/cut-over.sh</c> copies them to the service's database and
/// compares them before it starts the version with this migration.
/// </remarks>
public partial class _20261219135856_DropTrackingEvents : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DROP TABLE IF EXISTS waybill.tracking_events;");
        migrationBuilder.Sql("DROP SCHEMA IF EXISTS tracking CASCADE;");
    }

    /// <summary>Creates the table again, without its rows, as the monolith handed it over.</summary>
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "tracking_events",
            schema: "waybill",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                tracking_number = table.Column<string>(type: "text", nullable: false),
                shipment_id = table.Column<Guid>(type: "uuid", nullable: false),
                type = table.Column<string>(type: "text", nullable: false),
                description = table.Column<string>(type: "text", nullable: false),
                occurred_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
            },
            constraints: table => table.PrimaryKey("pk_tracking_events", x => x.id)
        );
        migrationBuilder.CreateIndex(
            name: "ix_tracking_events_tracking_number_occurred_at",
            schema: "waybill",
            table: "tracking_events",
            columns: ["tracking_number", "occurred_at"]
        );
    }
}
