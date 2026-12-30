using Microsoft.Extensions.Logging;

namespace MangaTranslator.Application.Storage;

public sealed record PendingDeletion(long Id, string Folder);

/// <summary>
/// Folders waiting to be deleted. Entries are written in the same transaction as the database change
/// that makes the files unnecessary, so that a crash cannot leave files behind.
/// </summary>
public interface IPendingDeletionQueue
{
    /// <summary>Schedules a folder for deletion unless the entry is removed before then.</summary>
    Task AddAsync(string folder, DateTimeOffset notBefore, CancellationToken cancellationToken);

    Task<IReadOnlyList<PendingDeletion>> GetDueAsync(DateTimeOffset now, CancellationToken cancellationToken);

    Task RemoveAsync(long id, CancellationToken cancellationToken);
}

/// <summary>Deletes files that are no longer needed.</summary>
public sealed partial class StorageCleanup(
    IPendingDeletionQueue queue,
    IFileStorage storage,
    TimeProvider timeProvider,
    ILogger<StorageCleanup> logger)
{
    public async Task DeleteDueAsync(CancellationToken cancellationToken)
    {
        foreach (var deletion in await queue.GetDueAsync(timeProvider.GetUtcNow(), cancellationToken))
        {
            try
            {
                await storage.DeleteFolderAsync(deletion.Folder, cancellationToken);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // The file may be open in another process. The entry stays in the queue and is tried again.
                LogDeletionFailed(exception, deletion.Folder);
                continue;
            }

            await queue.RemoveAsync(deletion.Id, cancellationToken);
        }
    }

    [LoggerMessage(LogLevel.Warning, "Could not delete the storage folder {Folder}. It will be tried again.")]
    private partial void LogDeletionFailed(Exception exception, string folder);
}
