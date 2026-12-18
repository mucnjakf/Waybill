using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Waybill.Pricing.Infrastructure.Persistence.Migrations;

/// <summary>
/// Gives Pricing its own schema. A database that ran the monolith's migrations hands its tariff table
/// over, rows and all, by moving it into the new schema; nothing is copied. A database without that
/// table gets a new one, with the same definition.
/// </summary>
public partial class _20261218114236_TakeOverTariffs : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(name: "pricing");

        migrationBuilder.Sql("ALTER TABLE IF EXISTS waybill.tariffs SET SCHEMA pricing;");
        migrationBuilder.Sql(
            """
            CREATE TABLE IF NOT EXISTS pricing.tariffs (
                id integer NOT NULL,
                service_level text NOT NULL,
                zone text NOT NULL,
                min_weight_kg numeric(6,3) NOT NULL,
                max_weight_kg numeric(6,3) NOT NULL,
                price_amount numeric(10,2) NOT NULL,
                price_currency text NOT NULL,
                CONSTRAINT pk_tariffs PRIMARY KEY (id)
            );
            """
        );
    }

    /// <summary>Hands the table back to the monolith's schema.</summary>
    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("ALTER TABLE pricing.tariffs SET SCHEMA waybill;");
}
