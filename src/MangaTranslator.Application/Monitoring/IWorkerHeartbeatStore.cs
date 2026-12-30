namespace MangaTranslator.Application.Monitoring;

public sealed record DependencyState(string Name, bool IsHealthy, string? Description);

public sealed record WorkerHeartbeat(DateTimeOffset LastSeenAt, IReadOnlyList<DependencyState> Dependencies);

/// <summary>Lets the API see whether the worker is running and what it can use.</summary>
public interface IWorkerHeartbeatStore
{
    Task RecordAsync(WorkerHeartbeat heartbeat, CancellationToken cancellationToken);

    /// <summary>Returns the latest heartbeat, or <c>null</c> if no worker has ever run.</summary>
    Task<WorkerHeartbeat?> GetLatestAsync(CancellationToken cancellationToken);
}
