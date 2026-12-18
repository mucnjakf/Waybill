using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Waybill.Shipments.Infrastructure.Persistence.Migrations;

/// <summary>
/// Gives Shipments its own schema, the last step of splitting the monolith's: the shipments move out
/// of <c>waybill</c> with their rows, constraints and indexes; nothing is copied. Only the history of
/// these migrations stays behind. The other modules' first migrations run after this one.
/// </summary>
public partial class _20261218223444_MoveShipmentsToTheirOwnSchema : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(name: "shipments");

        migrationBuilder.RenameTable(
            name: "shipments",
            schema: "waybill",
            newName: "shipments",
            newSchema: "shipments"
        );
    }

    /// <summary>Hands the table back to the monolith's schema.</summary>
    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.RenameTable(
            name: "shipments",
            schema: "shipments",
            newName: "shipments",
            newSchema: "waybill"
        );
}
