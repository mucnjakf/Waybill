using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Waybill.Shipments.Infrastructure.Persistence.Migrations;

/// <summary>
/// Removes the tariff table from this context's model without touching the database: the Pricing
/// module's first migration moves the table, with its rows, into the <c>pricing</c> schema.
/// </summary>
public partial class _20261218114232_HandOverTariffsToPricing : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder) { }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder) { }
}
