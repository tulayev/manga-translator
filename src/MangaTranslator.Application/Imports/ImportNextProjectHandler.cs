using MangaTranslator.Application.Projects;
using MangaTranslator.Application.Storage;
using MangaTranslator.Domain.Projects;
using Microsoft.Extensions.Logging;

namespace MangaTranslator.Application.Imports;

/// <summary>Turns the next waiting upload into the pages of its project.</summary>
public sealed partial class ImportNextProjectHandler(
    IImportQueue queue,
    IEnumerable<IUploadReader> readers,
    IImageInspector inspector,
    IFileStorage storage,
    UploadLimits limits,
    TimeProvider timeProvider,
    ILogger<ImportNextProjectHandler> logger)
{
    private static readonly TimeSpan Lease = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan RenewalInterval = TimeSpan.FromSeconds(30);

    /// <summary>Returns <c>false</c> when nothing is waiting.</summary>
    public async Task<bool> HandleAsync(CancellationToken cancellationToken)
    {
        var project = await queue.ClaimNextAsync(timeProvider.GetUtcNow(), Lease, cancellationToken);
        if (project is null)
        {
            return false;
        }

        if (project.Status != ProjectStatus.Importing)
        {
            LogFailed(project.Id, project.FailureReason, null);
            return true;
        }

        try
        {
            await ImportAsync(project, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await queue.ReleaseAsync(project.Id, project.ImportAttempt, CancellationToken.None);
            throw;
        }

        return true;
    }

    private async Task ImportAsync(Project project, CancellationToken cancellationToken)
    {
        LogStarted(project.Id, project.ImportAttempt);
        var skippedFiles = new List<SkippedFile>();
        string obsoleteFolder;

        try
        {
            await storage.DeleteFolderAsync(StorageKeys.PagesFolder(project.Id), cancellationToken);
            var pages = await ReadPagesAsync(project, skippedFiles, cancellationToken);
            if (pages.Count == 0)
            {
                throw new ImportFailedException(ImportFailureReason.NoUsablePages);
            }

            project.CompleteImport(pages, skippedFiles);
            obsoleteFolder = StorageKeys.UploadsFolder(project.Id);
        }
        catch (ClaimLostException)
        {
            // The project was deleted, or another worker took over. Its files are removed by that path.
            LogClaimLost(project.Id);
            return;
        }
        catch (ImportFailedException exception)
        {
            project.FailImport(exception.Reason, skippedFiles: skippedFiles);
            obsoleteFolder = StorageKeys.ProjectFolder(project.Id);
            LogFailed(project.Id, exception.Reason, exception.InnerException);
        }
        catch (StorageFullException exception)
        {
            project.FailImport(ImportFailureReason.StorageFull, skippedFiles: skippedFiles);
            obsoleteFolder = StorageKeys.ProjectFolder(project.Id);
            LogUnexpected(exception, project.Id, "storage-full");
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Parsers of untrusted files can fail in many ways. The user gets a reference to the logged details.
            var reference = Guid.NewGuid().ToString("N")[..12];
            project.FailImport(ImportFailureReason.Unexpected, reference, skippedFiles);
            obsoleteFolder = StorageKeys.ProjectFolder(project.Id);
            LogUnexpected(exception, project.Id, reference);
        }

        if (await queue.FinishAsync(project, obsoleteFolder, cancellationToken))
        {
            LogFinished(project.Id, project.Status, project.Pages.Count, project.SkippedFiles.Count);
        }
        else
        {
            LogClaimLost(project.Id);
        }
    }

    private async Task<IReadOnlyList<Page>> ReadPagesAsync(
        Project project,
        List<SkippedFile> skippedFiles,
        CancellationToken cancellationToken)
    {
        var pages = new List<Page>();
        var orderByName = false;
        var renewAt = timeProvider.GetUtcNow() + RenewalInterval;

        foreach (var file in project.UploadedFiles.OrderBy(file => file.Order))
        {
            var reader = readers.First(candidate => candidate.CanRead(file.Kind));
            orderByName |= reader.OrdersPagesByName;
            await using var upload = await storage.OpenReadAsync(file.StorageKey, cancellationToken);

            await foreach (var candidate in reader.ReadAsync(file, upload, cancellationToken))
            {
                if (timeProvider.GetUtcNow() >= renewAt)
                {
                    await RenewAsync(project, cancellationToken);
                    renewAt = timeProvider.GetUtcNow() + RenewalInterval;
                }

                await AddAsync(project, candidate, pages, skippedFiles, cancellationToken);
            }
        }

        return orderByName
            ? [.. pages.OrderBy(page => page.OriginalName, NaturalPathComparer.Instance)]
            : pages;
    }

    private async Task AddAsync(
        Project project,
        CandidatePage candidate,
        List<Page> pages,
        List<SkippedFile> skippedFiles,
        CancellationToken cancellationToken)
    {
        var name = FileNames.ForDisplay(candidate.OriginalName);
        var problem = candidate.SkipReason;
        byte[]? image = null;

        if (candidate.Content is not null)
        {
            try
            {
                image = await ReadLimitedAsync(candidate.Content, cancellationToken);
                problem = image is null ? SkipReason.FileTooLarge : CheckType(name, image);
            }
            catch (UnreadableEntryException)
            {
                problem = SkipReason.DamagedImage;
            }
        }

        var inspection = problem is null && image is not null
            ? inspector.Inspect(image)
            : new ImageInspection(problem ?? SkipReason.NotAnImage);

        if (inspection.Problem is { } reason)
        {
            skippedFiles.Add(new SkippedFile(name, reason));
            return;
        }

        if (pages.Count == limits.MaxPages)
        {
            throw new ImportFailedException(ImportFailureReason.TooManyPages);
        }

        var pageId = Guid.NewGuid();
        var key = StorageKeys.Page(project.Id, project.ImportAttempt, pageId);
        var format = FileKinds.FromContent(image)!.Value;
        await using var content = new MemoryStream(image!, writable: false);
        await storage.SaveAsync(key, content, cancellationToken);
        pages.Add(new Page(pageId, name, key, format, inspection.Width, inspection.Height));
    }

    private static SkipReason? CheckType(string name, ReadOnlySpan<byte> image)
    {
        var actual = FileKinds.FromContent(image[..Math.Min(image.Length, FileKinds.SignatureLength)]);
        if (actual is null || !FileKinds.IsImage(actual.Value))
        {
            return SkipReason.DamagedImage;
        }

        return FileKinds.TryFromName(name, out var expected) && expected != actual ? SkipReason.TypeMismatch : null;
    }

    private async Task<byte[]?> ReadLimitedAsync(Stream content, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[81_920];

        while (await content.ReadAsync(chunk, cancellationToken) is var count and > 0)
        {
            if (buffer.Length + count > limits.MaxImageBytes)
            {
                return null;
            }

            buffer.Write(chunk, 0, count);
        }

        return buffer.ToArray();
    }

    private async Task RenewAsync(Project project, CancellationToken cancellationToken)
    {
        var leaseExpiresAt = timeProvider.GetUtcNow() + Lease;
        if (!await queue.RenewAsync(project.Id, project.ImportAttempt, leaseExpiresAt, cancellationToken))
        {
            throw new ClaimLostException();
        }
    }

    [LoggerMessage(LogLevel.Information, "Importing project {ProjectId}, attempt {Attempt}.")]
    private partial void LogStarted(Guid projectId, int attempt);

    [LoggerMessage(LogLevel.Information,
        "Import of project {ProjectId} finished as {Status} with {PageCount} pages and {SkippedCount} skipped files.")]
    private partial void LogFinished(Guid projectId, ProjectStatus status, int pageCount, int skippedCount);

    [LoggerMessage(LogLevel.Warning, "Import of project {ProjectId} failed: {Reason}.")]
    private partial void LogFailed(Guid projectId, ImportFailureReason? reason, Exception? cause);

    [LoggerMessage(LogLevel.Error, "Import of project {ProjectId} failed unexpectedly. Reference {Reference}.")]
    private partial void LogUnexpected(Exception exception, Guid projectId, string reference);

    [LoggerMessage(LogLevel.Information, "Import of project {ProjectId} was abandoned: it no longer belongs to this worker.")]
    private partial void LogClaimLost(Guid projectId);

    private sealed class ClaimLostException : Exception;
}
