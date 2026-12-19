using JasperFx;
using Scalar.AspNetCore;
using Waybill.Api.Common;
using Waybill.Api.Notifications;
using Waybill.Infrastructure.Messaging;
using Waybill.Infrastructure.Notifications;
using Waybill.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(ApiJson.Configure);
builder.Services.AddNotifications(builder.Configuration, typeof(Program).Assembly);
builder.Services.UsePreGeneratedHandlers();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapOpenApi();
app.MapScalarApiReference();
app.MapDefaultEndpoints();

app.MapNotificationEndpoints();

return await app.RunJasperFxCommands(args);
