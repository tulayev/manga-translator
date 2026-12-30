using MangaTranslator.Application.Monitoring;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace MangaTranslator.Infrastructure.Health;

/// <summary>Reports whether the worker is running and which of its dependencies are unusable.</summary>
internal sealed class WorkerHealthCheck(IWorkerHeartbeatStore heartbeats, TimeProvider timeProvider) : IHealthCheck
{
    private static readonly TimeSpan MaxHeartbeatAge = TimeSpan.FromSeconds(60);

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var heartbeat = await heartbeats.GetLatestAsync(cancellationToken);
        if (heartbeat is null || timeProvider.GetUtcNow() - heartbeat.LastSeenAt > MaxHeartbeatAge)
        {
            return new HealthCheckResult(
                context.Registration.FailureStatus,
                "The worker is not running. Uploads are kept and processed once it starts.");
        }

        var problems = heartbeat.Dependencies
            .Where(dependency => !dependency.IsHealthy)
            .Select(dependency => $"{dependency.Name}: {dependency.Description ?? "not available"}")
            .ToList();
        return problems.Count == 0
            ? HealthCheckResult.Healthy("The worker is running.")
            : new HealthCheckResult(context.Registration.FailureStatus, string.Join(" ", problems));
    }
}
