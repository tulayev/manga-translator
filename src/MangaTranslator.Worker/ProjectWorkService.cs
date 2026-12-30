using MangaTranslator.Application.Imports;
using MangaTranslator.Application.Storage;

namespace MangaTranslator.Worker;

/// <summary>Repeatedly asks the application layer to do the next piece of waiting work.</summary>
public sealed partial class ProjectWorkService(
    IServiceScopeFactory scopes,
    ILogger<ProjectWorkService> logger) : BackgroundService
{
    private static readonly TimeSpan IdleDelay = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan ErrorDelay = TimeSpan.FromSeconds(10);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = TimeSpan.Zero;
            try
            {
                var didWork = await RunOnceAsync(stoppingToken);
                delay = didWork ? TimeSpan.Zero : IdleDelay;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // Usually the database is unavailable. Waiting work stays in the queue.
                LogFailed(exception);
                delay = ErrorDelay;
            }

            await Task.Delay(delay, stoppingToken);
        }
    }

    /// <summary>Handles due file deletions and at most one import. Returns whether an import was handled.</summary>
    public async Task<bool> RunOnceAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<StorageCleanup>().DeleteDueAsync(cancellationToken);
        return await scope.ServiceProvider.GetRequiredService<ImportNextProjectHandler>()
            .HandleAsync(cancellationToken);
    }

    [LoggerMessage(LogLevel.Error, "The worker could not process its queue. It will try again.")]
    private partial void LogFailed(Exception exception);
}
