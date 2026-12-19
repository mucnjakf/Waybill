using Scalar.AspNetCore;
using Waybill.Api.Common;
using Waybill.Api.Pricing;
using Waybill.Application.Pricing;
using Waybill.Infrastructure.Pricing;
using Waybill.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(ApiJson.Configure);
builder.Services.AddPricingApplication();
builder.Services.AddPricingInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapOpenApi();
app.MapScalarApiReference();
app.MapDefaultEndpoints();

app.MapPricingEndpoints();
app.MapInternalPricingEndpoints();

app.Run();
