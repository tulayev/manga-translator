using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace MangaTranslator.Worker;

/// <summary>Logs at startup whether the database, Ollama and the model files are usable.</summary>
public sealed partial class DependencyReportService(
    HealthCheckService healthChecks,
    ILogger<DependencyReportService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var report = await healthChecks.CheckHealthAsync(stoppingToken);

        foreach (var (name, entry) in report.Entries)
        {
            var level = entry.Status == HealthStatus.Healthy ? LogLevel.Information : LogLevel.Warning;
            LogDependency(level, name, entry.Status, entry.Description);
        }
    }

    [LoggerMessage(Message = "Dependency {Dependency} is {Status}. {Description}")]
    private partial void LogDependency(LogLevel level, string dependency, HealthStatus status, string? description);
}
