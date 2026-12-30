namespace MangaTranslator.Domain.Projects;

public enum FileKind
{
    Png,
    Jpeg,
    WebP,
    Zip,
    Rar,
    Pdf,
}

/// <summary>A file as the user sent it. Removed once its pages are imported.</summary>
public sealed record UploadedFile(int Order, string OriginalName, FileKind Kind, string StorageKey);
