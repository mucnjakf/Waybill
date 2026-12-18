using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Waybill.Shipments.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261217200652_InitialSchema : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(name: "waybill");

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
            name: "shipments",
            schema: "waybill",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                tracking_number = table.Column<string>(type: "text", nullable: false),
                service_level = table.Column<string>(type: "text", nullable: false),
                created_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
                status = table.Column<string>(type: "text", nullable: false),
                rejection_reason = table.Column<string>(type: "text", nullable: true),
                confirmed_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: true
                ),
                rejected_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: true
                ),
                cancelled_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: true
                ),
                picked_up_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: true
                ),
                delivered_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: true
                ),
                price_amount = table.Column<decimal>(
                    type: "numeric(10,2)",
                    precision: 10,
                    scale: 2,
                    nullable: false
                ),
                price_currency = table.Column<string>(type: "text", nullable: false),
                recipient_email = table.Column<string>(type: "text", nullable: false),
                recipient_name = table.Column<string>(type: "text", nullable: false),
                recipient_phone = table.Column<string>(type: "text", nullable: false),
                recipient_address_city = table.Column<string>(type: "text", nullable: false),
                recipient_address_country = table.Column<string>(type: "text", nullable: false),
                recipient_address_postal_code = table.Column<string>(type: "text", nullable: false),
                recipient_address_street = table.Column<string>(type: "text", nullable: false),
                sender_email = table.Column<string>(type: "text", nullable: false),
                sender_name = table.Column<string>(type: "text", nullable: false),
                sender_phone = table.Column<string>(type: "text", nullable: false),
                sender_address_city = table.Column<string>(type: "text", nullable: false),
                sender_address_country = table.Column<string>(type: "text", nullable: false),
                sender_address_postal_code = table.Column<string>(type: "text", nullable: false),
                sender_address_street = table.Column<string>(type: "text", nullable: false),
                parcels = table.Column<string>(type: "jsonb", nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_shipments", x => x.id);
            }
        );

        migrationBuilder.CreateTable(
            name: "tariffs",
            schema: "waybill",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false),
                service_level = table.Column<string>(type: "text", nullable: false),
                zone = table.Column<string>(type: "text", nullable: false),
                min_weight_kg = table.Column<decimal>(
                    type: "numeric(6,3)",
                    precision: 6,
                    scale: 3,
                    nullable: false
                ),
                max_weight_kg = table.Column<decimal>(
                    type: "numeric(6,3)",
                    precision: 6,
                    scale: 3,
                    nullable: false
                ),
                price_amount = table.Column<decimal>(
                    type: "numeric(10,2)",
                    precision: 10,
                    scale: 2,
                    nullable: false
                ),
                price_currency = table.Column<string>(type: "text", nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_tariffs", x => x.id);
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
                table.ForeignKey(
                    name: "fk_delivery_jobs_shipments_shipment_id",
                    column: x => x.shipment_id,
                    principalSchema: "waybill",
                    principalTable: "shipments",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict
                );
            }
        );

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

        migrationBuilder.CreateTable(
            name: "payments",
            schema: "waybill",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                shipment_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: false
                ),
                status = table.Column<string>(type: "text", nullable: false),
                provider_reference = table.Column<string>(type: "text", nullable: true),
                decline_reason = table.Column<string>(type: "text", nullable: true),
                captured_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: true
                ),
                voided_at = table.Column<DateTimeOffset>(
                    type: "timestamp with time zone",
                    nullable: true
                ),
                amount = table.Column<decimal>(
                    type: "numeric(10,2)",
                    precision: 10,
                    scale: 2,
                    nullable: false
                ),
                currency = table.Column<string>(type: "text", nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_payments", x => x.id);
                table.ForeignKey(
                    name: "fk_payments_shipments_shipment_id",
                    column: x => x.shipment_id,
                    principalSchema: "waybill",
                    principalTable: "shipments",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict
                );
            }
        );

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
            constraints: table =>
            {
                table.PrimaryKey("pk_tracking_events", x => x.id);
                table.ForeignKey(
                    name: "fk_tracking_events_shipments_shipment_id",
                    column: x => x.shipment_id,
                    principalSchema: "waybill",
                    principalTable: "shipments",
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
            name: "ix_notifications_shipment_id",
            schema: "waybill",
            table: "notifications",
            column: "shipment_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_payments_shipment_id",
            schema: "waybill",
            table: "payments",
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

        migrationBuilder.CreateIndex(
            name: "ix_shipments_tracking_number",
            schema: "waybill",
            table: "shipments",
            column: "tracking_number",
            unique: true
        );

        migrationBuilder.CreateIndex(
            name: "ix_tracking_events_shipment_id",
            schema: "waybill",
            table: "tracking_events",
            column: "shipment_id"
        );

        migrationBuilder.CreateIndex(
            name: "ix_tracking_events_tracking_number_occurred_at",
            schema: "waybill",
            table: "tracking_events",
            columns: new[] { "tracking_number", "occurred_at" }
        );
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "delivery_jobs", schema: "waybill");

        migrationBuilder.DropTable(name: "notifications", schema: "waybill");

        migrationBuilder.DropTable(name: "payments", schema: "waybill");

        migrationBuilder.DropTable(name: "tariffs", schema: "waybill");

        migrationBuilder.DropTable(name: "tracking_events", schema: "waybill");

        migrationBuilder.DropTable(name: "pickup_slots", schema: "waybill");

        migrationBuilder.DropTable(name: "shipments", schema: "waybill");
    }
}
