using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Waybill.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261219005821_DropTariffs : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "tariffs", schema: "waybill");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "tariffs",
            schema: "waybill",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false),
                max_weight_kg = table.Column<decimal>(
                    type: "numeric(6,3)",
                    precision: 6,
                    scale: 3,
                    nullable: false
                ),
                min_weight_kg = table.Column<decimal>(
                    type: "numeric(6,3)",
                    precision: 6,
                    scale: 3,
                    nullable: false
                ),
                service_level = table.Column<string>(type: "text", nullable: false),
                zone = table.Column<string>(type: "text", nullable: false),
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
}
