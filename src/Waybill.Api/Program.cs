using JasperFx;
using JasperFx.CodeGeneration;
using Scalar.AspNetCore;
using Waybill.Api.Common;
using Waybill.Billing.Api;
using Waybill.Billing.Infrastructure;
using Waybill.BuildingBlocks.Infrastructure;
using Waybill.Delivery.Api;
using Waybill.Delivery.Infrastructure;
using Waybill.Notifications.Api;
using Waybill.Notifications.Infrastructure;
using Waybill.Pricing.Api;
using Waybill.Pricing.Infrastructure;
using Waybill.ServiceDefaults;
using Waybill.Shipments.Api;
using Waybill.Shipments.Infrastructure;
using Waybill.Tracking.Api;
using Waybill.Tracking.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(ApiJson.Configure);

// Shipments comes first: its migrations are the monolith's, and the other modules take their tables
// over from that schema.
builder.Services.AddShipmentsModule(builder.Configuration);
builder.Services.AddPricingModule(builder.Configuration);
builder.Services.AddTrackingModule(builder.Configuration);
builder.Services.AddNotificationsModule(builder.Configuration);
builder.Services.AddBillingModule(builder.Configuration);
builder.Services.AddDeliveryModule(builder.Configuration);
builder.Services.AddHostInfrastructure(builder.Configuration, typeof(Program).Assembly);

// Every environment runs the handler code generated ahead of time (Internal/Generated, written by
// `dotnet run -- codegen write`), which is what the measured builds run.
builder.Services.CritterStackDefaults(defaults =>
{
    defaults.Development.GeneratedCodeMode = TypeLoadMode.Static;
    defaults.Development.AssertAllPreGeneratedTypesExist = true;
    defaults.Production.GeneratedCodeMode = TypeLoadMode.Static;
    defaults.Production.AssertAllPreGeneratedTypesExist = true;
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapOpenApi();
app.MapScalarApiReference();
app.MapDefaultEndpoints();

app.MapTrackingEndpoints();
app.MapShipmentEndpoints();
app.MapPricingEndpoints();
app.MapBillingEndpoints();
app.MapDeliveryEndpoints();
app.MapNotificationEndpoints();

return await app.RunJasperFxCommands(args);
