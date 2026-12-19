using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Waybill.Shipments.Infrastructure.Persistence.Migrations;

/// <summary>
/// Removes what is left of Delivery, which is now a service with a database of its own: in a database
/// of an earlier version its schema, in a new one the tables nobody took over.
/// </summary>
/// <remarks>
/// The rows are gone afterwards. <c>deploy/cut-over.sh</c> copies them to the service's database and
/// compares them before it starts the version with this migration.
/// </remarks>
public partial class _20261219191347_DropDelivery : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DROP TABLE IF EXISTS waybill.delivery_jobs, waybill.pickup_slots;");
        migrationBuilder.Sql("DROP SCHEMA IF EXISTS delivery CASCADE;");
    }

    /// <summary>Creates the tables again, without their rows, as the monolith handed them over.</summary>
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "pickup_slots",
            schema: "waybill",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                area = table.Column<int>(type: "integer", nullable: false),
                date = table.Column<DateOnly>(type: "date", nullable: false),
                window_start = table.Column<TimeOnly>(
                    type: "time without time zone",
                    nullable: false
                ),
                window_end = table.Column<TimeOnly>(
                    type: "time without time zone",
                    nullable: false
                ),
                capacity = table.Column<int>(type: "integer", nullable: false),
                reserved = table.Column<int>(type: "integer", nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_pickup_slots", x => x.id);
                table.CheckConstraint(
                    "ck_pickup_slots_reserved_within_capacity",
                    "reserved >= 0 AND reserved <= capacity"
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "delivery_jobs",
            schema: "waybill",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                shipment_id = table.Column<Guid>(type: "uuid", nullable: false),
                tracking_number = table.Column<string>(type: "text", nullable: false),
                area = table.Column<int>(type: "integer", nullable: false),
                pickup_slot_id = table.Column<Guid>(type: "uuid", nullable: false),
                assigned_courier = table.Column<string>(type: "text", nullable: false),
                created_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
                status = table.Column<string>(type: "text", nullable: false),
                picked_up_by = table.Column<string>(type: "text", nullable: true),
                picked_up_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: true
                ),
                delivered_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: true
                ),
                attempts = table.Column<string>(type: "jsonb", nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_delivery_jobs", x => x.id);
                table.ForeignKey(
                    name: "fk_delivery_jobs_pickup_slots_pickup_slot_id",
                    column: x => x.pickup_slot_id,
                    principalSchema: "waybill",
                    principalTable: "pickup_slots",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict
                );
            }
        );

        migrationBuilder.CreateIndex(
            name: "ix_delivery_jobs_pickup_slot_id",
            schema: "waybill",
            table: "delivery_jobs",
            column: "pickup_slot_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_delivery_jobs_shipment_id",
            schema: "waybill",
            table: "delivery_jobs",
            column: "shipment_id",
            unique: true
        );

        migrationBuilder.CreateIndex(
            name: "ix_pickup_slots_area_date_window_start",
            schema: "waybill",
            table: "pickup_slots",
            columns: new[] { "area", "date", "window_start" },
            unique: true
        );
    }
}
