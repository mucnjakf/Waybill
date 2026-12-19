using Waybill.AppHost;

var builder = DistributedApplication.CreateBuilder(args);

builder.AddDockerComposeEnvironment("compose").WithDashboard(false).WithHealthyStartup();

var postgres = builder
    .AddPostgres("postgres")
    .WithImageTag("19")
    .PublishWithHealthCheck("CMD", "pg_isready", "--username", "postgres");
var database = postgres.AddDatabase("waybill");
var notificationsDatabase = postgres.AddDatabase("notifications-database", "notifications");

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

var api = builder
    .AddDotnetProject("api", "../Waybill.Api")
    .WithReference(database)
    .WaitFor(database)
    .WithReference(externalSystems)
    .WaitFor(externalSystems)
    .WithReference(rabbitmq)
    .WaitFor(rabbitmq)
    .WithHttpHealthCheck(ComposeDeployment.HealthPath)
    .PublishAsService();

var notifications = builder
    .AddDotnetProject("notifications", "../Waybill.Notifications.Service")
    .WithReference(notificationsDatabase, connectionName: "notifications")
    .WaitFor(notificationsDatabase)
    .WithReference(externalSystems)
    .WaitFor(externalSystems)
    .WithReference(rabbitmq)
    .WaitFor(rabbitmq)
    .WithHttpHealthCheck(ComposeDeployment.HealthPath)
    .PublishAsService();

// The gateway waits for the Notifications service, which creates its queue on its first start: the
// broker drops an event for which no queue exists yet.
builder
    .AddDotnetProject("gateway", "../Waybill.Gateway")
    .WithReference(api)
    .WaitFor(api)
    .WithReference(notifications)
    .WaitFor(notifications)
    .WithHttpHealthCheck(ComposeDeployment.HealthPath)
    .PublishAsService()
    .PublishOnHostPort(5100)
    .WithExternalHttpEndpoints();

await builder.Build().RunAsync();
