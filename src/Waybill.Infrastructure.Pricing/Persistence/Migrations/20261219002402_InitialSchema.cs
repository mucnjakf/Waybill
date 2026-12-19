using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Waybill.Infrastructure.Pricing.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261219002402_InitialSchema : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(name: "pricing");

        migrationBuilder.CreateTable(
            name: "tariffs",
            schema: "pricing",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false),
                service_level = table.Column<string>(type: "text", nullable: false),
                zone = table.Column<string>(type: "text", nullable: false),
                min_weight_kg = table.Column<decimal>(
                    type: "numeric(6,3)",
                    precision: 6,
                    scale: 3,
                    nullable: false
                ),
                max_weight_kg = table.Column<decimal>(
                    type: "numeric(6,3)",
                    precision: 6,
                    scale: 3,
                    nullable: false
                ),
                price_amount = table.Column<decimal>(
                    type: "numeric(10,2)",
                    precision: 10,
                    scale: 2,
                    nullable: false
                ),
                price_currency = table.Column<string>(type: "text", nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_tariffs", x => x.id);
            }
        );
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "tariffs", schema: "pricing");
    }
}
