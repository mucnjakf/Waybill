using JasperFx;
using JasperFx.CodeGeneration;
using Scalar.AspNetCore;
using Waybill.Api.Common;
using Waybill.Api.Shipments;
using Waybill.Application;
using Waybill.Billing.Api;
using Waybill.Billing.Infrastructure;
using Waybill.Delivery.Api;
using Waybill.Delivery.Infrastructure;
using Waybill.Infrastructure;
using Waybill.Notifications.Api;
using Waybill.Notifications.Infrastructure;
using Waybill.Pricing.Api;
using Waybill.Pricing.Infrastructure;
using Waybill.ServiceDefaults;
using Waybill.Tracking.Api;
using Waybill.Tracking.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(ApiJson.Configure);
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration, typeof(Program).Assembly);

// The modules come after Shipments, the context not yet extracted, whose schema they take their
// tables from.
builder.Services.AddPricingModule(builder.Configuration);
builder.Services.AddTrackingModule(builder.Configuration);
builder.Services.AddNotificationsModule(builder.Configuration);
builder.Services.AddBillingModule(builder.Configuration);
builder.Services.AddDeliveryModule(builder.Configuration);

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
