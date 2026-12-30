using MangaTranslator.Application.Monitoring;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace MangaTranslator.Worker;

/// <summary>Regularly records that the worker is alive and which of its dependencies are usable.</summary>
public sealed partial class HeartbeatService(
    IServiceScopeFactory scopes,
    HealthCheckService healthChecks,
    TimeProvider timeProvider,
    ILogger<HeartbeatService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(15);

    private readonly Dictionary<string, HealthStatus> _lastStatuses = [];

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, timeProvider);
        do
        {
            try
            {
                await RecordAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // Usually the database is unavailable. The worker keeps trying until it returns.
                LogRecordingFailed(exception);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task RecordAsync(CancellationToken cancellationToken)
    {
        var report = await healthChecks.CheckHealthAsync(cancellationToken);
        LogChanges(report);

        await using var scope = scopes.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IWorkerHeartbeatStore>().RecordAsync(
            new WorkerHeartbeat(
                timeProvider.GetUtcNow(),
                [.. report.Entries.Select(entry => new DependencyState(
                    entry.Key, entry.Value.Status == HealthStatus.Healthy, entry.Value.Description))]),
            cancellationToken);
    }

    private void LogChanges(HealthReport report)
    {
        foreach (var (name, entry) in report.Entries)
        {
            if (_lastStatuses.TryGetValue(name, out var lastStatus) && lastStatus == entry.Status)
            {
                continue;
            }

            _lastStatuses[name] = entry.Status;
            var level = entry.Status == HealthStatus.Healthy ? LogLevel.Information : LogLevel.Warning;
            LogDependency(level, name, entry.Status, entry.Description);
        }
    }

    [LoggerMessage(Message = "Dependency {Dependency} is {Status}. {Description}")]
    private partial void LogDependency(LogLevel level, string dependency, HealthStatus status, string? description);

    [LoggerMessage(LogLevel.Error, "The worker heartbeat could not be recorded.")]
    private partial void LogRecordingFailed(Exception exception);
}
