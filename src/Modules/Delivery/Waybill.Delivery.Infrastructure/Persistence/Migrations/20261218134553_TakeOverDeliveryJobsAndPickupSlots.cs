using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Waybill.Delivery.Infrastructure.Persistence.Migrations;

/// <summary>
/// Gives Delivery its own schema. A database that ran the monolith's migrations hands its pickup
/// slots and delivery jobs over, rows, indexes, the capacity check and the key between them included,
/// by moving them into the new schema; nothing is copied. A database without those tables gets new
/// ones, with the same definitions.
/// </summary>
public partial class _20261218134553_TakeOverDeliveryJobsAndPickupSlots : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(name: "delivery");

        migrationBuilder.Sql(
            """
            ALTER TABLE IF EXISTS waybill.pickup_slots SET SCHEMA delivery;
            ALTER TABLE IF EXISTS waybill.delivery_jobs SET SCHEMA delivery;
            """
        );
        migrationBuilder.Sql(
            """
            CREATE TABLE IF NOT EXISTS delivery.pickup_slots (
                id uuid NOT NULL,
                area integer NOT NULL,
                date date NOT NULL,
                window_start time without time zone NOT NULL,
                window_end time without time zone NOT NULL,
                capacity integer NOT NULL,
                reserved integer NOT NULL,
                CONSTRAINT pk_pickup_slots PRIMARY KEY (id),
                CONSTRAINT ck_pickup_slots_reserved_within_capacity
                    CHECK (reserved >= 0 AND reserved <= capacity)
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ix_pickup_slots_area_date_window_start
                ON delivery.pickup_slots (area, date, window_start);

            CREATE TABLE IF NOT EXISTS delivery.delivery_jobs (
                id uuid NOT NULL,
                shipment_id uuid NOT NULL,
                tracking_number text NOT NULL,
                area integer NOT NULL,
                pickup_slot_id uuid NOT NULL,
                assigned_courier text NOT NULL,
                created_at timestamp with time zone NOT NULL,
                status text NOT NULL,
                picked_up_by text,
                picked_up_at timestamp with time zone,
                delivered_at timestamp with time zone,
                attempts jsonb NOT NULL,
                CONSTRAINT pk_delivery_jobs PRIMARY KEY (id),
                CONSTRAINT fk_delivery_jobs_pickup_slots_pickup_slot_id
                    FOREIGN KEY (pickup_slot_id) REFERENCES delivery.pickup_slots (id)
                    ON DELETE RESTRICT
            );
            CREATE INDEX IF NOT EXISTS ix_delivery_jobs_pickup_slot_id
                ON delivery.delivery_jobs (pickup_slot_id);
            CREATE UNIQUE INDEX IF NOT EXISTS ix_delivery_jobs_shipment_id
                ON delivery.delivery_jobs (shipment_id);
            """
        );
    }

    /// <summary>Hands the tables back to the monolith's schema.</summary>
    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql(
            """
            ALTER TABLE delivery.delivery_jobs SET SCHEMA waybill;
            ALTER TABLE delivery.pickup_slots SET SCHEMA waybill;
            """
        );
}
