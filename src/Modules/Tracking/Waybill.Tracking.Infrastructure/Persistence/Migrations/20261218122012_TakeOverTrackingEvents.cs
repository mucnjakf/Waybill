using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Waybill.Tracking.Infrastructure.Persistence.Migrations;

/// <summary>
/// Gives Tracking its own schema. A database that ran the monolith's migrations hands its tracking
/// event table over, rows and indexes included, by moving it into the new schema; nothing is copied.
/// A database without that table gets a new one, with the same definition.
/// </summary>
public partial class _20261218122012_TakeOverTrackingEvents : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(name: "tracking");

        migrationBuilder.Sql("ALTER TABLE IF EXISTS waybill.tracking_events SET SCHEMA tracking;");
        migrationBuilder.Sql(
            """
            CREATE TABLE IF NOT EXISTS tracking.tracking_events (
                id uuid NOT NULL,
                tracking_number text NOT NULL,
                shipment_id uuid NOT NULL,
                type text NOT NULL,
                description text NOT NULL,
                occurred_at timestamp with time zone NOT NULL,
                CONSTRAINT pk_tracking_events PRIMARY KEY (id)
            );
            CREATE INDEX IF NOT EXISTS ix_tracking_events_tracking_number_occurred_at
                ON tracking.tracking_events (tracking_number, occurred_at);
            """
        );
    }

    /// <summary>Hands the table back to the monolith's schema.</summary>
    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("ALTER TABLE tracking.tracking_events SET SCHEMA waybill;");
}
