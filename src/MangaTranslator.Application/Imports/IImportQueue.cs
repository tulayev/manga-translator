using MangaTranslator.Domain.Projects;

namespace MangaTranslator.Application.Imports;

/// <summary>Projects waiting to be imported. A claimed project belongs to one worker until its lease ends.</summary>
public interface IImportQueue
{
    /// <summary>Claims the oldest waiting project, or returns <c>null</c> when there is none.</summary>
    Task<Project?> ClaimNextAsync(DateTimeOffset now, TimeSpan lease, CancellationToken cancellationToken);

    /// <summary>Extends the claim. Returns <c>false</c> if the project was deleted or claimed again.</summary>
    Task<bool> RenewAsync(
        Guid projectId, int importAttempt, DateTimeOffset leaseExpiresAt, CancellationToken cancellationToken);

    /// <summary>Gives the project back after an orderly shutdown, without counting the attempt.</summary>
    Task ReleaseAsync(Guid projectId, int importAttempt, CancellationToken cancellationToken);

    /// <summary>
    /// Saves a finished import and schedules the deletion of the given folder in one step.
    /// Returns <c>false</c> if the project was deleted or claimed again.
    /// </summary>
    Task<bool> FinishAsync(Project project, string obsoleteFolder, CancellationToken cancellationToken);
}
