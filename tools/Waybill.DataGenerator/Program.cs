using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Waybill.BuildingBlocks.Infrastructure.Persistence;
using Waybill.DataGenerator;
using Waybill.DataGenerator.Generation;
using Waybill.DataGenerator.Loading;
using Waybill.Delivery.Infrastructure.Persistence.Seeding;

var builder = Host.CreateApplicationBuilder(
    new HostApplicationBuilderSettings { Args = args, ContentRootPath = AppContext.BaseDirectory }
);
var monolith = ConnectionString(ModuleDatabase.ConnectionStringName);
var notifications = ConnectionString(SeedNotificationsDatabase.ConnectionStringName);
var tracking = ConnectionString(SeedTrackingDatabase.ConnectionStringName);
var pricing = ConnectionString(SeedPricingDatabase.ConnectionStringName);
var billing = ConnectionString(SeedBillingDatabase.ConnectionStringName);
var delivery = ConnectionString(SeedDeliveryDatabase.ConnectionStringName);
var dataSetOptions = Bind<DataSetOptions>(builder.Configuration, DataSetOptions.Section);
var pickupSlots = Bind<PickupSlotOptions>(builder.Configuration, PickupSlotOptions.Section);

using var host = builder.Build();
var logger = host
    .Services.GetRequiredService<ILoggerFactory>()
    .CreateLogger("Waybill.DataGenerator");
var stopwatch = Stopwatch.StartNew();

var dataSet = DataSetGenerator.Generate(dataSetOptions, pickupSlots);
GeneratorLog.Generated(logger, dataSet, dataSetOptions.Seed, stopwatch.Elapsed);

await SeedDatabase.SeedAsync(monolith, dataSet, CancellationToken.None);
await SeedNotificationsDatabase.SeedAsync(notifications, dataSet, CancellationToken.None);
await SeedTrackingDatabase.SeedAsync(tracking, dataSet, CancellationToken.None);
await SeedPricingDatabase.SeedAsync(pricing, CancellationToken.None);
await SeedBillingDatabase.SeedAsync(billing, dataSet, CancellationToken.None);
await SeedDeliveryDatabase.SeedAsync(delivery, dataSet, CancellationToken.None);
GeneratorLog.Seeded(logger, stopwatch.Elapsed);

string ConnectionString(string name) =>
    builder.Configuration.GetConnectionString(name) is { Length: > 0 } connectionString
        ? connectionString
        : throw new InvalidOperationException(
            $"Set ConnectionStrings:{name} to the database to seed."
        );

static T Bind<T>(IConfiguration configuration, string section)
    where T : class
{
    var options = configuration.GetRequiredSection(section).Get<T>()
        ?? throw new InvalidOperationException($"The section {section} is empty.");
    Validator.ValidateObject(options, new ValidationContext(options), validateAllProperties: true);
    return options;
}
