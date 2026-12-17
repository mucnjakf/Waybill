namespace Waybill.ExternalSystems.Simulation;

/// <summary>The names under which the simulated providers are registered and controlled.</summary>
public static class SimulatedProviders
{
    public const string Payments = "payments";

    public const string Notifications = "notifications";

    public static IReadOnlyList<string> All { get; } = [Payments, Notifications];

    extension(IHostApplicationBuilder builder)
    {
        /// <summary>
        /// Registers one simulator per provider, configured from <c>ExternalSystems:{Name}</c>.
        /// </summary>
        public void AddSimulatedProviders()
        {
            foreach (var name in All)
            {
                var section = $"ExternalSystems:{name}";
                var behaviour = builder.Configuration.GetSection(section).Get<ProviderBehaviour>()
                    ?? new ProviderBehaviour(LatencyMs: 0, FailureRate: 0m);
                if (behaviour.Problems() is [var problem, ..])
                {
                    throw new InvalidOperationException($"{section}: {problem}");
                }

                builder.Services.AddKeyedSingleton(name, new ProviderSimulator(name, behaviour));
            }
        }
    }
}
