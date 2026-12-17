using Waybill.ExternalSystems.Control;
using Waybill.ExternalSystems.Notifications;
using Waybill.ExternalSystems.Payments;
using Waybill.ExternalSystems.Simulation;
using Waybill.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddProblemDetails();
builder.Services.AddOptions<PaymentRules>().BindConfiguration(PaymentRules.Section);
builder.AddSimulatedProviders();

var app = builder.Build();

app.UseExceptionHandler();
app.MapDefaultEndpoints();
app.MapPaymentEndpoints();
app.MapNotificationEndpoints();
app.MapControlEndpoints();

app.Run();
