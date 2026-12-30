namespace MangaTranslator.Domain.Projects;

public sealed class Page
{
    private Page()
    {
    }

    public Page(Guid id, string originalName, string storageKey, FileKind format, int width, int height)
    {
        Id = id;
        OriginalName = originalName;
        StorageKey = storageKey;
        Format = format;
        Width = width;
        Height = height;
    }

    public Guid Id { get; private set; }

    /// <summary>Position in the project, starting at 1.</summary>
    public int Number { get; internal set; }

    public string OriginalName { get; private set; } = string.Empty;

    public string StorageKey { get; private set; } = string.Empty;

    public FileKind Format { get; private set; }

    /// <summary>Width as displayed, after applying any rotation stored in the file.</summary>
    public int Width { get; private set; }

    /// <summary>Height as displayed, after applying any rotation stored in the file.</summary>
    public int Height { get; private set; }
}

public sealed record SkippedFile(string OriginalName, SkipReason Reason);
