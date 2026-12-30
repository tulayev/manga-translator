namespace MangaTranslator.Application.Projects;

/// <summary>Limits from docs/specs/002-upload-and-import/spec.md. Both hosts must use the same values.</summary>
public sealed class UploadLimits
{
    public const string SectionName = "UploadLimits";

    private const long Megabyte = 1024 * 1024;

    public long MaxUploadBytes { get; set; } = 500 * Megabyte;

    public long MaxImageBytes { get; set; } = 30 * Megabyte;

    public int MaxPages { get; set; } = 500;

    public long MaxImagePixels { get; set; } = 50_000_000;

    public int MaxImageSide { get; set; } = 40_000;

    public int MinImageSide { get; set; } = 100;

    public int MaxArchiveEntries { get; set; } = 2_000;

    public long MaxUnpackedBytes { get; set; } = 2_048 * Megabyte;

    public int MaxCompressionRatio { get; set; } = 100;
}
