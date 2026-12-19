using Microsoft.EntityFrameworkCore;
using Npgsql;
using Waybill.DataGenerator.Loading;
using Waybill.DataGenerator.Tests.Support;
using Waybill.Domain.Common;
using Waybill.Domain.Delivery;
using Waybill.Infrastructure.Persistence;

namespace Waybill.DataGenerator.Tests;

/// <summary>
/// Loads a data set into PostgreSQL and reads it back through the application's own model, so a
/// column, a value format or a JSON property that EF Core would not read fails here.
/// </summary>
public sealed class SeedDatabaseTests(PostgresFixture postgres)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_seeded_database_reads_back_through_the_application_model()
    {
        var dataSet = TestDataSets.Generate(shipments: 400);
        var connectionString = postgres.NewDatabase();

        await SeedDatabase.SeedAsync(connectionString, dataSet, Cancellation);

        await using var dbContext = Open(connectionString);
        (await dbContext.Shipments.ToListAsync(Cancellation)).Should().HaveCount(400);
        (await dbContext.Payments.ToListAsync(Cancellation)).Should().HaveCount(400);
        (await dbContext.DeliveryJobs.ToListAsync(Cancellation)).Should().HaveCount(400);
        (await dbContext.TrackingEvents.ToListAsync(Cancellation))
            .Should()
            .HaveSameCount(dataSet.TrackingEvents);
        (await dbContext.Notifications.ToListAsync(Cancellation))
            .Should()
            .HaveSameCount(dataSet.Notifications);
        (await dbContext.PickupSlots.ToListAsync(Cancellation))
            .Sum(s => s.Reserved)
            .Should()
            .Be(dataSet.PickupSlots.Sum(s => s.Reserved));
    }

    [Fact]
    public async Task Parcels_and_delivery_attempts_read_back_with_their_values()
    {
        var dataSet = TestDataSets.Generate(shipments: 400);
        var connectionString = postgres.NewDatabase();
        var generated = dataSet.DeliveryJobs.First(j => j.Attempts.Count > 1);
        var shipmentRow = dataSet.Shipments.Single(s => s.Id == generated.ShipmentId);
        await SeedDatabase.SeedAsync(connectionString, dataSet, Cancellation);

        await using var dbContext = Open(connectionString);
        var job = await dbContext.DeliveryJobs.SingleAsync(
            j => j.ShipmentId == ShipmentId.From(generated.ShipmentId),
            Cancellation
        );
        var shipment = await dbContext.Shipments.SingleAsync(
            s => s.Id == ShipmentId.From(generated.ShipmentId),
            Cancellation
        );

        job.Attempts.Select(a => (a.AttemptedAt, a.Successful, a.ReceivedBy, a.FailureReason))
            .Should()
            .Equal(
                generated.Attempts.Select(a =>
                    (a.AttemptedAt, a.Successful, a.ReceivedBy, a.FailureReason)
                )
            );
        job.Status.Should().Be(DeliveryStatus.Delivered);
        shipment
            .Parcels.Select(p => (p.WeightKg, p.LengthCm, p.WidthCm, p.HeightCm))
            .Should()
            .Equal(
                shipmentRow.Parcels.Select(p => (p.WeightKg, p.LengthCm, p.WidthCm, p.HeightCm))
            );
        shipment.Sender.Address.City.Should().Be(shipmentRow.Sender.Address.City);
    }

    [Fact]
    public async Task A_database_that_already_holds_data_is_refused()
    {
        var connectionString = postgres.NewDatabase();
        await SeedDatabase.SeedAsync(
            connectionString,
            TestDataSets.Generate(shipments: 50),
            Cancellation
        );

        var again = () =>
            SeedDatabase.SeedAsync(
                connectionString,
                TestDataSets.Generate(shipments: 50),
                Cancellation
            );

        await again
            .Should()
            .ThrowAsync<InvalidOperationException>()
            .WithMessage("*already holds data*");
    }

    [Fact]
    public async Task The_pricing_database_gets_the_tariff_table_once()
    {
        var connectionString = postgres.NewDatabase();

        await SeedPricingDatabase.SeedAsync(connectionString, Cancellation);
        await SeedPricingDatabase.SeedAsync(connectionString, Cancellation);

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(Cancellation);
        await using var count = new NpgsqlCommand(
            "select count(*) from pricing.tariffs",
            connection
        );
        (await count.ExecuteScalarAsync(Cancellation)).Should().Be(60L);
    }

    private static WaybillDbContext Open(string connectionString) =>
        new(
            WaybillDatabase
                .Configure(new DbContextOptionsBuilder<WaybillDbContext>(), connectionString)
                .Options
        );
}
