using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Waybill.Shipments.Infrastructure.Persistence.Migrations;

/// <summary>
/// Removes the notification table from this context's model. The table itself is not dropped: the
/// Notifications module's first migration moves it, with its rows, into the <c>notifications</c>
/// schema. Only its foreign key to the shipments is dropped, because no module references another
/// module's tables; the index on the shipment stays, since the module lists notifications by it.
/// </summary>
public partial class _20261218125329_HandOverNotificationsToNotifications : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropForeignKey(
            name: "fk_notifications_shipments_shipment_id",
            schema: "waybill",
            table: "notifications"
        );

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.AddForeignKey(
            name: "fk_notifications_shipments_shipment_id",
            schema: "waybill",
            table: "notifications",
            column: "shipment_id",
            principalSchema: "waybill",
            principalTable: "shipments",
            principalColumn: "id",
            onDelete: ReferentialAction.Restrict
        );
}
