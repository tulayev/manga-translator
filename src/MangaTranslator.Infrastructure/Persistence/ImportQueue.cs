using MangaTranslator.Application.Imports;
using MangaTranslator.Application.Storage;
using MangaTranslator.Domain.Projects;
using Microsoft.EntityFrameworkCore;

namespace MangaTranslator.Infrastructure.Persistence;

/// <summary>Uses the projects table as a queue. Row locks keep two workers from claiming the same project.</summary>
internal sealed class ImportQueue(MangaTranslatorDbContext database, TimeProvider timeProvider) : IImportQueue
{
    public async Task<Project?> ClaimNextAsync(
        DateTimeOffset now, TimeSpan lease, CancellationToken cancellationToken)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var waiting = await database.Database
            .SqlQuery<Guid>($"""
                SELECT "Id" AS "Value" FROM projects
                WHERE "Status" = 'Importing'
                  AND ("ImportLeaseExpiresAt" IS NULL OR "ImportLeaseExpiresAt" < {now})
                ORDER BY "CreatedAt"
                LIMIT 1
                FOR UPDATE SKIP LOCKED
                """)
            .ToListAsync(cancellationToken);
        if (waiting.Count == 0)
        {
            return null;
        }

        var project = await database.Projects
            .AsSplitQuery()
            .SingleAsync(candidate => candidate.Id == waiting[0], cancellationToken);
        if (!project.TryBeginImport(now + lease))
        {
            AddDeletion(StorageKeys.ProjectFolder(project.Id));
        }

        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return project;
    }

    public async Task<bool> RenewAsync(
        Guid projectId, int importAttempt, DateTimeOffset leaseExpiresAt, CancellationToken cancellationToken) =>
        await Claimed(projectId, importAttempt).ExecuteUpdateAsync(
            update => update.SetProperty(project => project.ImportLeaseExpiresAt, leaseExpiresAt),
            cancellationToken) == 1;

    public Task ReleaseAsync(Guid projectId, int importAttempt, CancellationToken cancellationToken) =>
        Claimed(projectId, importAttempt).ExecuteUpdateAsync(
            update => update
                .SetProperty(project => project.ImportLeaseExpiresAt, (DateTimeOffset?)null)
                .SetProperty(project => project.ImportAttempt, importAttempt - 1),
            cancellationToken);

    public async Task<bool> FinishAsync(Project project, string obsoleteFolder, CancellationToken cancellationToken)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var stillClaimed = await database.Database
            .SqlQuery<Guid>($"""
                SELECT "Id" AS "Value" FROM projects
                WHERE "Id" = {project.Id}
                  AND "Status" = 'Importing'
                  AND "ImportAttempt" = {project.ImportAttempt}
                FOR UPDATE
                """)
            .ToListAsync(cancellationToken);
        if (stillClaimed.Count == 0)
        {
            return false;
        }

        // Pages carry identifiers chosen by the application, so they must be marked as new explicitly.
        database.AddRange(project.Pages);
        AddDeletion(obsoleteFolder);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private IQueryable<Project> Claimed(Guid projectId, int importAttempt) =>
        database.Projects.Where(project =>
            project.Id == projectId
            && project.Status == ProjectStatus.Importing
            && project.ImportAttempt == importAttempt);

    private void AddDeletion(string folder) =>
        database.PendingDeletions.Add(new PendingDeletionRecord
        {
            Folder = folder,
            NotBefore = timeProvider.GetUtcNow(),
        });
}
