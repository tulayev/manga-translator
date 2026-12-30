using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace MangaTranslator.UnitTests.Health;

internal static class HealthCheckContexts
{
    public static HealthCheckContext For(IHealthCheck check) => new()
    {
        Registration = new HealthCheckRegistration("test", check, HealthStatus.Degraded, tags: null),
    };
}
