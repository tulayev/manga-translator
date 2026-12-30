using System.Diagnostics.CodeAnalysis;
using MangaTranslator.Domain.Projects;

namespace MangaTranslator.Application.Projects;

/// <summary>Recognises supported files by extension, declared type and actual content.</summary>
public static class FileKinds
{
    /// <summary>How many leading bytes <see cref="FromContent"/> needs.</summary>
    public const int SignatureLength = 12;

    // Browsers send these when they do not know the type, so they say nothing about the content.
    private static readonly HashSet<string> UndeclaredTypes =
        new(StringComparer.OrdinalIgnoreCase) { "", "application/octet-stream", "binary/octet-stream" };

    private static readonly Dictionary<FileKind, KindDescription> Descriptions = new()
    {
        [FileKind.Png] = new([".png"], ["image/png"]),
        [FileKind.Jpeg] = new([".jpg", ".jpeg"], ["image/jpeg", "image/jpg"]),
        [FileKind.WebP] = new([".webp"], ["image/webp"]),
        [FileKind.Zip] = new(
            [".zip", ".cbz"],
            ["application/zip", "application/x-zip-compressed", "application/x-zip", "application/x-cbz",
                "application/vnd.comicbook+zip"]),
        [FileKind.Rar] = new(
            [".rar", ".cbr"],
            ["application/vnd.rar", "application/x-rar-compressed", "application/x-rar", "application/x-cbr",
                "application/x-compressed", "application/vnd.comicbook-rar"]),
        [FileKind.Pdf] = new([".pdf"], ["application/pdf", "application/x-pdf"]),
    };

    public static bool IsImage(FileKind kind) => kind is FileKind.Png or FileKind.Jpeg or FileKind.WebP;

    public static bool IsArchive(FileKind kind) => kind is FileKind.Zip or FileKind.Rar;

    public static string GetImageMediaType(FileKind kind) => Descriptions[kind].MediaTypes[0];

    public static bool TryFromName(string fileName, [NotNullWhen(true)] out FileKind? kind)
    {
        var extension = Path.GetExtension(fileName);
        kind = Descriptions
            .Where(pair => pair.Value.Extensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
            .Select(pair => (FileKind?)pair.Key)
            .FirstOrDefault();
        return kind is not null;
    }

    public static bool AgreesWithDeclaredType(FileKind kind, string? mediaType)
    {
        var type = (mediaType ?? string.Empty).Split(';')[0].Trim();
        return UndeclaredTypes.Contains(type)
            || Descriptions[kind].MediaTypes.Contains(type, StringComparer.OrdinalIgnoreCase);
    }

    public static FileKind? FromContent(ReadOnlySpan<byte> start)
    {
        if (start.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))
        {
            return FileKind.Png;
        }

        if (start.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]))
        {
            return FileKind.Jpeg;
        }

        if (start.StartsWith("RIFF"u8) && start.Length >= SignatureLength && start[8..].StartsWith("WEBP"u8))
        {
            return FileKind.WebP;
        }

        if (start.StartsWith("PK\u0003\u0004"u8) || start.StartsWith("PK\u0005\u0006"u8))
        {
            return FileKind.Zip;
        }

        if (start.StartsWith("Rar!\u001a\u0007"u8))
        {
            return FileKind.Rar;
        }

        return start.StartsWith("%PDF-"u8) ? FileKind.Pdf : null;
    }

    private sealed record KindDescription(string[] Extensions, string[] MediaTypes);
}
