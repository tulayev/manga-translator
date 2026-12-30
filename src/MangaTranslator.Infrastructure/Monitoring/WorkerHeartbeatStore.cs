using System.Text.Json;
using MangaTranslator.Application.Monitoring;
using MangaTranslator.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MangaTranslator.Infrastructure.Monitoring;

internal sealed class WorkerHeartbeatStore(MangaTranslatorDbContext database) : IWorkerHeartbeatStore
{
    private const string WorkerName = "worker";

    public async Task RecordAsync(WorkerHeartbeat heartbeat, CancellationToken cancellationToken)
    {
        var dependencies = JsonSerializer.Serialize(heartbeat.Dependencies);
        await database.Database.ExecuteSqlAsync($"""
            INSERT INTO worker_heartbeats ("WorkerName", "LastSeenAt", "Dependencies")
            VALUES ({WorkerName}, {heartbeat.LastSeenAt}, {dependencies}::jsonb)
            ON CONFLICT ("WorkerName") DO UPDATE
            SET "LastSeenAt" = EXCLUDED."LastSeenAt", "Dependencies" = EXCLUDED."Dependencies"
            """, cancellationToken);
    }

    public async Task<WorkerHeartbeat?> GetLatestAsync(CancellationToken cancellationToken)
    {
        var record = await database.WorkerHeartbeats
            .AsNoTracking()
            .OrderByDescending(heartbeat => heartbeat.LastSeenAt)
            .FirstOrDefaultAsync(cancellationToken);
        return record is null
            ? null
            : new WorkerHeartbeat(
                record.LastSeenAt,
                JsonSerializer.Deserialize<IReadOnlyList<DependencyState>>(record.Dependencies) ?? []);
    }
}
