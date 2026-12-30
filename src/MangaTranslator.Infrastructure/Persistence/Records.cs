namespace MangaTranslator.Infrastructure.Persistence;

internal sealed class PendingDeletionRecord
{
    public long Id { get; init; }

    public required string Folder { get; init; }

    public required DateTimeOffset NotBefore { get; init; }
}

internal sealed class WorkerHeartbeatRecord
{
    public required string WorkerName { get; init; }

    public required DateTimeOffset LastSeenAt { get; set; }

    /// <summary>The dependency states as JSON.</summary>
    public required string Dependencies { get; set; }
}
