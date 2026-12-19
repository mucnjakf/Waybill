using Waybill.AppHost;

var builder = DistributedApplication.CreateBuilder(args);

builder.AddDockerComposeEnvironment("compose").WithDashboard(false).WithHealthyStartup();

var postgres = builder
    .AddPostgres("postgres")
    .WithImageTag("19")
    .PublishWithHealthCheck("CMD", "pg_isready", "--username", "postgres");
var notificationsDatabase = postgres.AddDatabase("notifications-database", "notifications");
var trackingDatabase = postgres.AddDatabase("tracking-database", "tracking");
var pricingDatabase = postgres.AddDatabase("pricing-database", "pricing");
var billingDatabase = postgres.AddDatabase("billing-database", "billing");
var deliveryDatabase = postgres.AddDatabase("delivery-database", "delivery");
var shipmentsDatabase = postgres.AddDatabase("shipments-database", "shipments");

const int amqpPort = 5672;
var rabbitmq = builder
    .AddRabbitMQ("rabbitmq")
    .WithImageTag("4.4")
    .PublishWithTcpHealthCheck(amqpPort);

// The experiment harness reaches the mock providers' control endpoints on this host port.
var externalSystems = builder
    .AddDotnetProject("external-systems", "../../tools/Waybill.ExternalSystems")
    .WithHttpHealthCheck(ComposeDeployment.HealthPath)
    .PublishAsService()
    .PublishOnHostPort(5300);

var pricing = builder
    .AddDotnetProject("pricing", "../Modules/Pricing/Waybill.Pricing.Service")
    .WithReference(pricingDatabase, connectionName: "waybill")
    .WaitFor(pricingDatabase)
    .WithHttpHealthCheck(ComposeDeployment.HealthPath)
    .PublishAsService();

var delivery = builder
    .AddDotnetProject("delivery", "../Modules/Delivery/Waybill.Delivery.Service")
    .WithReference(deliveryDatabase, connectionName: "waybill")
    .WaitFor(deliveryDatabase)
    .WithReference(rabbitmq)
    .WaitFor(rabbitmq)
    .WithHttpHealthCheck(ComposeDeployment.HealthPath)
    .PublishAsService();

var shipments = builder
    .AddDotnetProject("shipments", "../Modules/Shipments/Waybill.Shipments.Service")
    .WithReference(shipmentsDatabase, connectionName: "waybill")
    .WaitFor(shipmentsDatabase)
    .WithReference(pricing)
    .WaitFor(pricing)
    .WithReference(delivery)
    .WaitFor(delivery)
    .WithReference(rabbitmq)
    .WaitFor(rabbitmq)
    .WithHttpHealthCheck(ComposeDeployment.HealthPath)
    .PublishAsService();

var notifications = builder
    .AddDotnetProject("notifications", "../Modules/Notifications/Waybill.Notifications.Service")
    .WithReference(notificationsDatabase, connectionName: "waybill")
    .WaitFor(notificationsDatabase)
    .WithReference(externalSystems)
    .WaitFor(externalSystems)
    .WithReference(rabbitmq)
    .WaitFor(rabbitmq)
    .WithHttpHealthCheck(ComposeDeployment.HealthPath)
    .PublishAsService();

var tracking = builder
    .AddDotnetProject("tracking", "../Modules/Tracking/Waybill.Tracking.Service")
    .WithReference(trackingDatabase, connectionName: "waybill")
    .WaitFor(trackingDatabase)
    .WithReference(rabbitmq)
    .WaitFor(rabbitmq)
    .WithHttpHealthCheck(ComposeDeployment.HealthPath)
    .PublishAsService();

var billing = builder
    .AddDotnetProject("billing", "../Modules/Billing/Waybill.Billing.Service")
    .WithReference(billingDatabase, connectionName: "waybill")
    .WaitFor(billingDatabase)
    .WithReference(externalSystems)
    .WaitFor(externalSystems)
    .WithReference(rabbitmq)
    .WaitFor(rabbitmq)
    .WithHttpHealthCheck(ComposeDeployment.HealthPath)
    .PublishAsService();

// The gateway waits for every consumer of events, not only for what it routes to: the broker drops an
// event for which no queue exists yet, and a consumer creates its queue on its first start.
builder
    .AddDotnetProject("gateway", "../Waybill.Gateway")
    .WithReference(shipments)
    .WaitFor(shipments)
    .WithReference(notifications)
    .WaitFor(notifications)
    .WithReference(tracking)
    .WaitFor(tracking)
    .WithReference(pricing)
    .WaitFor(pricing)
    .WithReference(billing)
    .WaitFor(billing)
    .WithReference(delivery)
    .WaitFor(delivery)
    .WithHttpHealthCheck(ComposeDeployment.HealthPath)
    .PublishAsService()
    .PublishOnHostPort(5100)
    .WithExternalHttpEndpoints();

await builder.Build().RunAsync();
