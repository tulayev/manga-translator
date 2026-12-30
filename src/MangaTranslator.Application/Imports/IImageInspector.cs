using MangaTranslator.Domain.Projects;

namespace MangaTranslator.Application.Imports;

public sealed record ImageInspection(SkipReason? Problem, int Width = 0, int Height = 0);

/// <summary>Checks that an image can be decoded and stays within the size limits.</summary>
public interface IImageInspector
{
    /// <summary>Checks dimensions before decoding, so that an oversized image cannot exhaust memory.</summary>
    ImageInspection Inspect(ReadOnlyMemory<byte> image);
}
