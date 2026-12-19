using Aspire.Hosting.Docker;
using Aspire.Hosting.Docker.Resources.ServiceNodes;

namespace Waybill.AppHost;

/// <summary>
/// How the resources run under Docker Compose, the deployment used for measurement. Compose on its own
/// starts a service as soon as its dependencies have started; here every service has a health check,
/// starts only once its dependencies are healthy, and is restarted by the container runtime after a
/// crash.
/// </summary>
internal static class ComposeDeployment
{
    public const string HealthPath = "/health";

    /// <summary>
    /// The project name when Compose starts the generated file, so that containers have the same names
    /// in every stage (<c>waybill-api-1</c>). <c>aspire deploy</c> passes a project name of its own.
    /// </summary>
    private const string ProjectName = "waybill";

    private const string ImageTag = "latest";

    private const string RestartPolicy = "unless-stopped";

    private const string Healthy = "service_healthy";

    /// <summary>
    /// Requests the health endpoint over bash's <c>/dev/tcp</c>, because the .NET base image has no
    /// HTTP client. Starting a .NET process instead would cost tens of milliseconds of CPU per probe in
    /// every container, which would weigh more on a stage with more containers. <c>$$</c> keeps
    /// Compose from interpolating the variable, which the container itself sets.
    /// </summary>
    private const string HttpProbe =
        "exec 3<>/dev/tcp/127.0.0.1/$${HTTP_PORTS%%;*}"
        + $" && printf 'GET {HealthPath} HTTP/1.0\\r\\n\\r\\n' >&3"
        + " && head -n 1 <&3 | grep -q ' 200 '";

    extension(IResourceBuilder<DockerComposeEnvironmentResource> compose)
    {
        /// <summary>A fixed project name, and for every service a restart policy and healthy dependencies.</summary>
        public IResourceBuilder<DockerComposeEnvironmentResource> WithHealthyStartup() =>
            compose.ConfigureComposeFile(file =>
            {
                file.Name = ProjectName;
                foreach (var service in file.Services.Values)
                {
                    service.Restart = RestartPolicy;
                    foreach (var dependency in service.DependsOn.Values)
                    {
                        dependency.Condition = Healthy;
                    }
                }
            });
    }

    extension<T>(IResourceBuilder<T> resource)
        where T : IComputeResource
    {
        /// <summary>A Compose health check that requests the service's health endpoint.</summary>
        public IResourceBuilder<T> PublishWithHttpHealthCheck() =>
            resource.PublishWithHealthCheck("CMD", "bash", "-c", HttpProbe);

        /// <summary>
        /// A Compose health check that opens a connection to a port of the container. For RabbitMQ: its
        /// own check, <c>rabbitmq-diagnostics ping</c>, starts an Erlang program that takes seconds of CPU
        /// per probe, about half a core all the time, which would count against the one stage that has
        /// a broker.
        /// </summary>
        public IResourceBuilder<T> PublishWithTcpHealthCheck(int port) =>
            resource.PublishWithHealthCheck(
                "CMD",
                "bash",
                "-c",
                $"exec 3<>/dev/tcp/127.0.0.1/{port}"
            );

        /// <summary>A Compose health check that runs the given command in the container.</summary>
        public IResourceBuilder<T> PublishWithHealthCheck(params string[] test) =>
            resource.PublishAsDockerComposeService(
                (_, service) =>
                    service.Healthcheck = new Healthcheck
                    {
                        Test = [.. test],
                        Interval = "5s",
                        Timeout = "3s",
                        Retries = 5,
                        StartPeriod = "30s",
                    }
            );

        /// <summary>Publishes the service's container port on a fixed port of the host.</summary>
        public IResourceBuilder<T> PublishOnHostPort(int hostPort) =>
            resource.PublishAsDockerComposeService(
                (_, service) =>
                    service.Ports = [
                        $"{hostPort}:{service.Ports.Concat(service.Expose).Distinct().Single()}",
                    ]
            );

        /// <summary>
        /// A .NET service, published as a container image with a health check. The Compose file refers to
        /// the image by the tag it is built with, so that <c>aspire do prepare-compose</c> produces images
        /// and a Compose file that match, and the stack can then be started by Compose alone.
        /// </summary>
        public IResourceBuilder<T> PublishAsService()
        {
            // Experimental, but the only way to name the tag that the Compose file refers to.
#pragma warning disable ASPIREPIPELINES003
            resource
                .WithContainerBuildOptions(options => options.LocalImageTag = ImageTag)
                .WithRemoteImageTag(ImageTag);
#pragma warning restore ASPIREPIPELINES003
            return resource.PublishWithHttpHealthCheck();
        }
    }
}
