using MangaTranslator.Domain.Projects;

namespace MangaTranslator.Application.Projects;

public sealed record ProjectSummary(
    Guid Id,
    string Name,
    ProjectStatus Status,
    Language TargetLanguage,
    Language? SourceLanguage,
    int PageCount,
    DateTimeOffset CreatedAt);

/// <summary>Project access for users. Every method sees only the projects of the given owner.</summary>
public interface IProjectRepository
{
    /// <summary>Adds the project and cancels the planned deletion of its storage folder in one step.</summary>
    Task AddAsync(Project project, CancellationToken cancellationToken);

    Task<Project?> FindAsync(Guid ownerId, Guid projectId, CancellationToken cancellationToken);

    Task<Page?> FindPageAsync(Guid ownerId, Guid projectId, Guid pageId, CancellationToken cancellationToken);

    /// <summary>Returns one page of results, newest first, and the total number of projects.</summary>
    Task<(IReadOnlyList<ProjectSummary> Items, int TotalCount)> ListAsync(
        Guid ownerId, int skip, int take, CancellationToken cancellationToken);

    /// <summary>Deletes the project and schedules the deletion of its files. Returns <c>false</c> if not found.</summary>
    Task<bool> DeleteAsync(Guid ownerId, Guid projectId, CancellationToken cancellationToken);
}
