using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Waybill.Billing.Infrastructure.Persistence.Migrations;

/// <summary>
/// Gives Billing its own schema. A database that ran the monolith's migrations hands its payment
/// table over, rows and indexes included, by moving it into the new schema; nothing is copied. A
/// database without that table gets a new one, with the same definition.
/// </summary>
public partial class _20261218132008_TakeOverPayments : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(name: "billing");

        migrationBuilder.Sql("ALTER TABLE IF EXISTS waybill.payments SET SCHEMA billing;");
        migrationBuilder.Sql(
            """
            CREATE TABLE IF NOT EXISTS billing.payments (
                id uuid NOT NULL,
                shipment_id uuid NOT NULL,
                created_at timestamp with time zone NOT NULL,
                status text NOT NULL,
                provider_reference text,
                decline_reason text,
                captured_at timestamp with time zone,
                voided_at timestamp with time zone,
                amount numeric(10,2) NOT NULL,
                currency text NOT NULL,
                CONSTRAINT pk_payments PRIMARY KEY (id)
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ix_payments_shipment_id
                ON billing.payments (shipment_id);
            """
        );
    }

    /// <summary>Hands the table back to the monolith's schema.</summary>
    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("ALTER TABLE billing.payments SET SCHEMA waybill;");
}
