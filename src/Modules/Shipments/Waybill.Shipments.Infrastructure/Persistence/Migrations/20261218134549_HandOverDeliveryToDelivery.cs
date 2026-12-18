using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Waybill.Shipments.Infrastructure.Persistence.Migrations;

/// <summary>
/// Removes the delivery jobs and the pickup slots from this context's model. The tables themselves
/// are not dropped: the Delivery module's first migration moves them, with their rows, into the
/// <c>delivery</c> schema. Only the delivery jobs' foreign key to the shipments is dropped, because
/// no module references another module's tables; the key from the jobs to their slots stays, since
/// both tables move together, and so does the unique index on the shipment.
/// </summary>
public partial class _20261218134549_HandOverDeliveryToDelivery : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropForeignKey(
            name: "fk_delivery_jobs_shipments_shipment_id",
            schema: "waybill",
            table: "delivery_jobs"
        );

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.AddForeignKey(
            name: "fk_delivery_jobs_shipments_shipment_id",
            schema: "waybill",
            table: "delivery_jobs",
            column: "shipment_id",
            principalSchema: "waybill",
            principalTable: "shipments",
            principalColumn: "id",
            onDelete: ReferentialAction.Restrict
        );
}
