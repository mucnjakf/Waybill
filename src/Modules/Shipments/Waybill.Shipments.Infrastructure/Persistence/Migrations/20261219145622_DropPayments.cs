using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Waybill.Shipments.Infrastructure.Persistence.Migrations;

/// <summary>
/// Removes what is left of Billing, which is now a service with a database of its own: in a database
/// of an earlier version its schema, in a new one the table nobody took over.
/// </summary>
/// <remarks>
/// The rows are gone afterwards. <c>deploy/cut-over.sh</c> copies them to the service's database and
/// compares them before it starts the version with this migration.
/// </remarks>
public partial class _20261219145622_DropPayments : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DROP TABLE IF EXISTS waybill.payments;");
        migrationBuilder.Sql("DROP SCHEMA IF EXISTS billing CASCADE;");
    }

    /// <summary>Creates the table again, without its rows, as the monolith handed it over.</summary>
    protected override void Down(MigrationBuilder migrationBuilder)
    {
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
                amount = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                currency = table.Column<string>(type: "text", nullable: false),
            },
            constraints: table => table.PrimaryKey("pk_payments", x => x.id)
        );
        migrationBuilder.CreateIndex(
            name: "ix_payments_shipment_id",
            schema: "waybill",
            table: "payments",
            column: "shipment_id",
            unique: true
        );
    }
}
