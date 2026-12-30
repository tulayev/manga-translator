using MangaTranslator.Application.Storage;
using Microsoft.EntityFrameworkCore;

namespace MangaTranslator.Infrastructure.Persistence;

internal sealed class PendingDeletionQueue(MangaTranslatorDbContext database) : IPendingDeletionQueue
{
    private const int BatchSize = 50;

    public async Task AddAsync(string folder, DateTimeOffset notBefore, CancellationToken cancellationToken)
    {
        database.PendingDeletions.Add(new PendingDeletionRecord { Folder = folder, NotBefore = notBefore });
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PendingDeletion>> GetDueAsync(
        DateTimeOffset now, CancellationToken cancellationToken) =>
        await database.PendingDeletions
            .Where(deletion => deletion.NotBefore <= now)
            .OrderBy(deletion => deletion.NotBefore)
            .Take(BatchSize)
            .Select(deletion => new PendingDeletion(deletion.Id, deletion.Folder))
            .ToListAsync(cancellationToken);

    public Task RemoveAsync(long id, CancellationToken cancellationToken) =>
        database.PendingDeletions.Where(deletion => deletion.Id == id).ExecuteDeleteAsync(cancellationToken);
}
