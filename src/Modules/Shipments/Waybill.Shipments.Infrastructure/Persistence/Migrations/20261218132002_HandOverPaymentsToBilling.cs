using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Waybill.Shipments.Infrastructure.Persistence.Migrations;

/// <summary>
/// Removes the payment table from this context's model. The table itself is not dropped: the Billing
/// module's first migration moves it, with its rows, into the <c>billing</c> schema. Only its foreign
/// key to the shipments is dropped, because no module references another module's tables; the
/// unique index on the shipment stays, since a shipment still has at most one payment.
/// </summary>
public partial class _20261218132002_HandOverPaymentsToBilling : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropForeignKey(
            name: "fk_payments_shipments_shipment_id",
            schema: "waybill",
            table: "payments"
        );

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.AddForeignKey(
            name: "fk_payments_shipments_shipment_id",
            schema: "waybill",
            table: "payments",
            column: "shipment_id",
            principalSchema: "waybill",
            principalTable: "shipments",
            principalColumn: "id",
            onDelete: ReferentialAction.Restrict
        );
}
