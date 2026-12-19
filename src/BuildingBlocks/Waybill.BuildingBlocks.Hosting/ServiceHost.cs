using System.Reflection;
using JasperFx;
using JasperFx.CodeGeneration;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Scalar.AspNetCore;
using Waybill.BuildingBlocks.Infrastructure;
using Waybill.ServiceDefaults;

namespace Waybill.BuildingBlocks.Hosting;

/// <summary>
/// What every host around one or more modules has in common: the defaults of all deployables, the error
/// and JSON conventions, the API description, the health checks and the messaging.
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
    )
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.AddServiceDefaults();
        builder.Services.AddProblemDetails();
        builder.Services.ConfigureHttpJsonOptions(ApiJson.Configure);

        addModules(builder.Services, builder.Configuration);
        builder.Services.AddHostInfrastructure(builder.Configuration, hostAssembly);
        builder.Services.CritterStackDefaults(RunGeneratedHandlersOnly);

        var app = builder.Build();

        app.UseExceptionHandler();
        app.UseStatusCodePages();

        app.MapOpenApi();
        app.MapScalarApiReference();
        app.MapDefaultEndpoints();
        mapEndpoints(app);

        return app.RunJasperFxCommands(args);
    }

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
