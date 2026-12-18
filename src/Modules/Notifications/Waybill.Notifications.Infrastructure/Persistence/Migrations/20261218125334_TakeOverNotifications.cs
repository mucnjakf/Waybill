using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Waybill.Notifications.Infrastructure.Persistence.Migrations;

/// <summary>
/// Gives Notifications its own schema. A database that ran the monolith's migrations hands its
/// notification table over, rows and indexes included, by moving it into the new schema; nothing is
/// copied. A database without that table gets a new one, with the same definition.
/// </summary>
/// <remarks>
/// The contact details of the shipments already confirmed are copied once from Shipments' schema,
/// which is migrated first, so that their later milestones can still be reported; new shipments bring
/// theirs with the confirmation. This is the only read of another schema, and it happens at the
/// cut-over only.
/// </remarks>
public partial class _20261218125334_TakeOverNotifications : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(name: "notifications");

        migrationBuilder.Sql(
            "ALTER TABLE IF EXISTS waybill.notifications SET SCHEMA notifications;"
        );
        migrationBuilder.Sql(
            """
            CREATE TABLE IF NOT EXISTS notifications.notifications (
                id uuid NOT NULL,
                shipment_id uuid NOT NULL,
                channel text NOT NULL,
                recipient text NOT NULL,
                template text NOT NULL,
                status text NOT NULL,
                created_at timestamp with time zone NOT NULL,
                provider_message_id text,
                error text,
                CONSTRAINT pk_notifications PRIMARY KEY (id)
            );
            CREATE INDEX IF NOT EXISTS ix_notifications_shipment_id
                ON notifications.notifications (shipment_id);
            """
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
            constraints: table => table.PrimaryKey("pk_shipment_contacts", x => x.shipment_id)
        );

        migrationBuilder.Sql(
            """
            DO $$
            BEGIN
                IF to_regclass('shipments.shipments') IS NOT NULL THEN
                    INSERT INTO notifications.shipment_contacts
                        (shipment_id, sender_email, recipient_email, recipient_phone)
                    SELECT id, sender_email, recipient_email, recipient_phone
                    FROM shipments.shipments
                    WHERE status NOT IN ('Pending', 'Rejected');
                END IF;
            END
            $$;
            """
        );
    }

    /// <summary>Drops the copied contact details and hands the table back to the monolith's schema.</summary>
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "shipment_contacts", schema: "notifications");
        migrationBuilder.Sql("ALTER TABLE notifications.notifications SET SCHEMA waybill;");
    }
}
