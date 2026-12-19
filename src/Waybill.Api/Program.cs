using Scalar.AspNetCore;
using Waybill.Api.Billing;
using Waybill.Api.Common;
using Waybill.Api.Delivery;
using Waybill.Api.Pricing;
using Waybill.Api.Shipments;
using Waybill.Api.Tracking;
using Waybill.Application;
using Waybill.Infrastructure;
using Waybill.Infrastructure.Messaging;
using Waybill.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(ApiJson.Configure);
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration, typeof(Program).Assembly);
builder.Services.UsePreGeneratedHandlers();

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

app.Run();
