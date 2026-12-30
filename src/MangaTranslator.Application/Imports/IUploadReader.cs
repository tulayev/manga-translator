using MangaTranslator.Domain.Projects;

namespace MangaTranslator.Application.Imports;

/// <summary>One possible page found in an upload: either its content or the reason it cannot be used.</summary>
/// <param name="Content">Valid only until the next page is requested.</param>
public sealed record CandidatePage(string OriginalName, Stream? Content, SkipReason? SkipReason = null)
{
    public static CandidatePage Skipped(string originalName, SkipReason reason) => new(originalName, null, reason);
}

/// <summary>Finds the possible pages in one kind of upload, one at a time.</summary>
public interface IUploadReader
{
    bool CanRead(FileKind kind);

    /// <summary>Whether pages must be put in name order. Otherwise they keep the order in which they are read.</summary>
    bool OrdersPagesByName { get; }

    /// <exception cref="ImportFailedException">The upload as a whole cannot be used.</exception>
    IAsyncEnumerable<CandidatePage> ReadAsync(
        UploadedFile file, Stream content, CancellationToken cancellationToken);
}

/// <summary>An upload that cannot be imported, for a known reason.</summary>
public sealed class ImportFailedException(ImportFailureReason reason, Exception? innerException = null)
    : Exception($"The import failed: {reason}.", innerException)
{
    public ImportFailureReason Reason { get; } = reason;
}

/// <summary>One file inside an upload cannot be read, while the rest may still be usable.</summary>
public sealed class UnreadableEntryException(Exception innerException)
    : Exception("The file inside the upload could not be read.", innerException);
