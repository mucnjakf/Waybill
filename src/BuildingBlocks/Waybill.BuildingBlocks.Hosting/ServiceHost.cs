using System.Reflection;
using JasperFx;
using JasperFx.CodeGeneration;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Scalar.AspNetCore;
using Waybill.BuildingBlocks.Application;
using Waybill.BuildingBlocks.Infrastructure;
using Waybill.ServiceDefaults;

namespace Waybill.BuildingBlocks.Hosting;

/// <summary>
/// What every host around one or more modules has in common: the defaults of all deployables, the error
/// and JSON conventions, the API description, the health checks and, if it needs it, the messaging.
/// </summary>
public static class ServiceHost
{
    /// <summary>Runs the host, or the command given in the arguments, such as <c>codegen write</c>.</summary>
    /// <param name="args">The program's arguments.</param>
    /// <param name="hostAssembly">
    /// The host's assembly, which holds the message handler code generated ahead of time.
    /// </param>
    /// <param name="addModules">
    /// Registers the modules, in the order their schemas are migrated, and the API description
    /// (<c>AddOpenApi</c>): the compiler collects the descriptions for the project that calls it.
    /// </param>
    /// <param name="mapEndpoints">Maps the modules' endpoints.</param>
    public static Task<int> RunAsync(
        string[] args,
        Assembly hostAssembly,
        Action<IServiceCollection, IConfiguration> addModules,
        Action<IEndpointRouteBuilder> mapEndpoints
    ) =>
        Build(
                args,
                (services, configuration) =>
                {
                    addModules(services, configuration);
                    services.AddHostInfrastructure(configuration, hostAssembly);
                    services.CritterStackDefaults(RunGeneratedHandlersOnly);
                },
                mapEndpoints
            )
            .RunJasperFxCommands(args);

    /// <summary>
    /// Runs a host whose modules neither publish nor receive messages. It needs no broker and has no
    /// generated handler code.
    /// </summary>
    /// <param name="args">The program's arguments.</param>
    /// <param name="addModules">Registers the modules and the API description, as above.</param>
    /// <param name="mapEndpoints">Maps the modules' endpoints.</param>
    public static Task RunAsync(
        string[] args,
        Action<IServiceCollection, IConfiguration> addModules,
        Action<IEndpointRouteBuilder> mapEndpoints
    ) =>
        Build(
                args,
                (services, configuration) =>
                {
                    addModules(services, configuration);
                    services.AddHostInfrastructure();
                },
                mapEndpoints
            )
            .RunAsync();

    private static WebApplication Build(
        string[] args,
        Action<IServiceCollection, IConfiguration> addServices,
        Action<IEndpointRouteBuilder> mapEndpoints
    )
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.AddServiceDefaults();
        builder.Services.AddProblemDetails();
        builder.Services.ConfigureHttpJsonOptions(ApiJson.Configure);

        addServices(builder.Services, builder.Configuration);

        var app = builder.Build();

        app.UseExceptionHandler(new ExceptionHandlerOptions { StatusCodeSelector = StatusCodeOf });
        app.UseStatusCodePages();

        app.MapOpenApi();
        app.MapScalarApiReference();
        app.MapDefaultEndpoints();
        mapEndpoints(app);
        return app;
    }

    private static int StatusCodeOf(Exception exception) =>
        exception switch
        {
            BadHttpRequestException badRequest => badRequest.StatusCode,
            ServiceUnavailableException => StatusCodes.Status503ServiceUnavailable,
            _ => StatusCodes.Status500InternalServerError,
        };

    /// <summary>
    /// Every environment runs the handler code generated ahead of time (<c>Internal/Generated</c> in the
    /// host, written by <c>dotnet run -- codegen write</c>), which is what the measured builds run.
    /// </summary>
    private static void RunGeneratedHandlersOnly(JasperFxOptions defaults)
    {
        defaults.Development.GeneratedCodeMode = TypeLoadMode.Static;
        defaults.Development.AssertAllPreGeneratedTypesExist = true;
        defaults.Production.GeneratedCodeMode = TypeLoadMode.Static;
        defaults.Production.AssertAllPreGeneratedTypesExist = true;
    }
}
