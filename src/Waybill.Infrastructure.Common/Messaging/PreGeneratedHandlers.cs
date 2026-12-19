using JasperFx;
using JasperFx.CodeGeneration;
using Microsoft.Extensions.DependencyInjection;

namespace Waybill.Infrastructure.Messaging;

public static class PreGeneratedHandlers
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Lets every environment run the handler code generated ahead of time (Internal/Generated in
        /// the host, written by <c>dotnet run -- codegen write</c>). Without it Wolverine compiles the
        /// code when the host starts, also in a host that only publishes.
        /// </summary>
        public void UsePreGeneratedHandlers() =>
            services.CritterStackDefaults(defaults =>
            {
                defaults.Development.GeneratedCodeMode = TypeLoadMode.Static;
                defaults.Development.AssertAllPreGeneratedTypesExist = true;
                defaults.Production.GeneratedCodeMode = TypeLoadMode.Static;
                defaults.Production.AssertAllPreGeneratedTypesExist = true;
            });
    }
}
