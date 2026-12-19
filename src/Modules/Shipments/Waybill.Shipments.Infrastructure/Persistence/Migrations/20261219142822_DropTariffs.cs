using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Waybill.Shipments.Infrastructure.Persistence.Migrations;

/// <summary>
/// Removes what is left of Pricing, which is now a service with a database of its own: in a database
/// of an earlier version its schema, in a new one the table nobody took over.
/// </summary>
/// <remarks>
/// The tariffs are not copied before. They are reference data, which the service creates itself.
/// </remarks>
public partial class _20261219142822_DropTariffs : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DROP TABLE IF EXISTS waybill.tariffs;");
        migrationBuilder.Sql("DROP SCHEMA IF EXISTS pricing CASCADE;");
    }

    /// <summary>Creates the table again, without its rows, as the monolith handed it over.</summary>
    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.CreateTable(
            name: "tariffs",
            schema: "waybill",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false),
                service_level = table.Column<string>(type: "text", nullable: false),
                zone = table.Column<string>(type: "text", nullable: false),
                min_weight_kg = table.Column<decimal>(type: "numeric(6,3)", nullable: false),
                max_weight_kg = table.Column<decimal>(type: "numeric(6,3)", nullable: false),
                price_amount = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                price_currency = table.Column<string>(type: "text", nullable: false),
            },
            constraints: table => table.PrimaryKey("pk_tariffs", x => x.id)
        );
}
