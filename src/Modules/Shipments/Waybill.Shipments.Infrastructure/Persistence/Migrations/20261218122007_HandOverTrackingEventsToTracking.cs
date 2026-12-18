using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Waybill.Shipments.Infrastructure.Persistence.Migrations;

/// <summary>
/// Removes the tracking event table from this context's model. The table itself is not dropped: the
/// Tracking module's first migration moves it, with its rows, into the <c>tracking</c> schema. Only
/// its foreign key to the shipments, and the index that served it, are dropped, because no module
/// references another module's tables.
/// </summary>
public partial class _20261218122007_HandOverTrackingEventsToTracking : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "fk_tracking_events_shipments_shipment_id",
            schema: "waybill",
            table: "tracking_events"
        );
        migrationBuilder.DropIndex(
            name: "ix_tracking_events_shipment_id",
            schema: "waybill",
            table: "tracking_events"
        );
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "ix_tracking_events_shipment_id",
            schema: "waybill",
            table: "tracking_events",
            column: "shipment_id"
        );
        migrationBuilder.AddForeignKey(
            name: "fk_tracking_events_shipments_shipment_id",
            schema: "waybill",
            table: "tracking_events",
            column: "shipment_id",
            principalSchema: "waybill",
            principalTable: "shipments",
            principalColumn: "id",
            onDelete: ReferentialAction.Restrict
        );
    }
}
