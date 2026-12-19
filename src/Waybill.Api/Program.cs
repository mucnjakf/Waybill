using Scalar.AspNetCore;
using Waybill.Api.Billing;
using Waybill.Api.Common;
using Waybill.Api.Delivery;
using Waybill.Api.Notifications;
using Waybill.Api.Pricing;
using Waybill.Api.Shipments;
using Waybill.Api.Tracking;
using Waybill.Application;
using Waybill.Application.Shipments;
using Waybill.Infrastructure;
using Waybill.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(ApiJson.Configure);
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler(
    new ExceptionHandlerOptions
    {
        StatusCodeSelector = exception =>
            exception switch
            {
                BadHttpRequestException badRequest => badRequest.StatusCode,
                PricingUnavailableException => StatusCodes.Status503ServiceUnavailable,
                _ => StatusCodes.Status500InternalServerError,
            },
    }
);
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

app.Run();
