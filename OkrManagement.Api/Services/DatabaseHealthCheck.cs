using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace OkrManagement.Api.Services
{
    /// <summary>
    /// What the host acts on. A build whose migration fails is unhealthy, so the
    /// host keeps the version before it. A database that cannot be reached is only
    /// degraded, which still answers 200: restarting the API would not bring the
    /// database back, and would leave callers without an answer in the meantime.
    /// </summary>
    public sealed class DatabaseHealthCheck(DatabaseInitializer database) : IHealthCheck
    {
        // Shorter than the host is willing to wait for the probe.
        private static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(3);

        public async Task<HealthCheckResult> CheckHealthAsync(
            HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            switch (database.State)
            {
                case DatabaseState.Starting:
                    return HealthCheckResult.Unhealthy("The database is being prepared.");
                case DatabaseState.Failed:
                    return HealthCheckResult.Unhealthy("Migrating or seeding the database failed.");
                case DatabaseState.Unreachable:
                    return HealthCheckResult.Degraded("The database cannot be reached.");
            }

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(ProbeTimeout);

            return await database.CanConnectAsync(timeout.Token)
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Degraded("The database cannot be reached.");
        }
    }
}
