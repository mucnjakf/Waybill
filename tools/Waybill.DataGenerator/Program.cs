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
var connectionString = builder.Configuration.GetConnectionString(
    ModuleDatabase.ConnectionStringName
);
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        $"Set ConnectionStrings:{ModuleDatabase.ConnectionStringName} to the database to seed."
    );
}

var dataSetOptions = Bind<DataSetOptions>(builder.Configuration, DataSetOptions.Section);
var pickupSlots = Bind<PickupSlotOptions>(builder.Configuration, PickupSlotOptions.Section);

using var host = builder.Build();
var logger = host
    .Services.GetRequiredService<ILoggerFactory>()
    .CreateLogger("Waybill.DataGenerator");
var stopwatch = Stopwatch.StartNew();

var dataSet = DataSetGenerator.Generate(dataSetOptions, pickupSlots);
GeneratorLog.Generated(logger, dataSet, dataSetOptions.Seed, stopwatch.Elapsed);

await SeedDatabase.SeedAsync(connectionString, dataSet, CancellationToken.None);
GeneratorLog.Seeded(logger, stopwatch.Elapsed);

static T Bind<T>(IConfiguration configuration, string section)
    where T : class
{
    var options = configuration.GetRequiredSection(section).Get<T>()
        ?? throw new InvalidOperationException($"The section {section} is empty.");
    Validator.ValidateObject(options, new ValidationContext(options), validateAllProperties: true);
    return options;
}
