using MangaTranslator.Application.Projects;
using MangaTranslator.Application.Storage;
using MangaTranslator.Domain.Projects;
using Microsoft.EntityFrameworkCore;

namespace MangaTranslator.Infrastructure.Persistence;

internal sealed class ProjectRepository(MangaTranslatorDbContext database, TimeProvider timeProvider)
    : IProjectRepository
{
    public async Task AddAsync(Project project, CancellationToken cancellationToken)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var folder = StorageKeys.ProjectFolder(project.Id);
        var cancelledDeletions = await database.PendingDeletions
            .Where(deletion => deletion.Folder == folder)
            .ExecuteDeleteAsync(cancellationToken);
        if (cancelledDeletions == 0)
        {
            throw new InvalidOperationException("The stored files of this upload have already expired.");
        }

        database.Projects.Add(project);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public Task<Project?> FindAsync(Guid ownerId, Guid projectId, CancellationToken cancellationToken) =>
        database.Projects
            .AsNoTracking()
            .AsSplitQuery()
            .Include(project => project.Pages.OrderBy(page => page.Number))
            .SingleOrDefaultAsync(
                project => project.Id == projectId && project.OwnerId == ownerId, cancellationToken);

    public Task<Page?> FindPageAsync(
        Guid ownerId, Guid projectId, Guid pageId, CancellationToken cancellationToken) =>
        database.Projects
            .AsNoTracking()
            .Where(project => project.Id == projectId && project.OwnerId == ownerId)
            .SelectMany(project => project.Pages)
            .SingleOrDefaultAsync(page => page.Id == pageId, cancellationToken);

    public async Task<(IReadOnlyList<ProjectSummary> Items, int TotalCount)> ListAsync(
        Guid ownerId, int skip, int take, CancellationToken cancellationToken)
    {
        var owned = database.Projects.AsNoTracking().Where(project => project.OwnerId == ownerId);
        var totalCount = await owned.CountAsync(cancellationToken);
        var items = await owned
            .OrderByDescending(project => project.CreatedAt)
            .ThenBy(project => project.Id)
            .Skip(skip)
            .Take(take)
            .Select(project => new ProjectSummary(
                project.Id,
                project.Name,
                project.Status,
                project.TargetLanguage,
                project.SourceLanguage,
                project.Pages.Count,
                project.CreatedAt))
            .ToListAsync(cancellationToken);
        return (items, totalCount);
    }

    public async Task<bool> DeleteAsync(Guid ownerId, Guid projectId, CancellationToken cancellationToken)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var deletedCount = await database.Projects
            .Where(project => project.Id == projectId && project.OwnerId == ownerId)
            .ExecuteDeleteAsync(cancellationToken);
        if (deletedCount == 0)
        {
            return false;
        }

        database.PendingDeletions.Add(new PendingDeletionRecord
        {
            Folder = StorageKeys.ProjectFolder(projectId),
            NotBefore = timeProvider.GetUtcNow(),
        });
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }
}
