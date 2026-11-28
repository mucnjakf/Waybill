var builder = DistributedApplication.CreateBuilder(args);

builder.AddDockerComposeEnvironment("compose").WithDashboard(false);

var postgres = builder.AddPostgres("postgres").WithImageTag("19");
var database = postgres.AddDatabase("waybill");

var externalSystems = builder.AddDotnetProject(
    "external-systems",
    "../../tools/Waybill.ExternalSystems"
);

var api = builder
    .AddDotnetProject("api", "../Waybill.Api")
    .WithReference(database)
    .WaitFor(database)
    .WithReference(externalSystems)
    .WaitFor(externalSystems);

builder
    .AddDotnetProject("gateway", "../Waybill.Gateway")
    .WithReference(api)
    .WaitFor(api)
    .WithExternalHttpEndpoints();

builder.Build().Run();
