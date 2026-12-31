using MangaTranslator.Application.Imaging;
using MangaTranslator.Domain.Projects;

namespace MangaTranslator.Application.Reading;

/// <summary>A piece of text as it was read, usually one line or one vertical column.</summary>
public sealed record OcrFragment(string Text, double Confidence, PixelBox Box, bool IsVertical)
{
    /// <summary>Estimated size of one letter, also when the fragment covers several columns.</summary>
    public double LetterSize => Math.Min(
        Math.Min(Box.Width, Box.Height), Math.Sqrt(1.5 * Box.Area / Math.Max(1, Text.Length)));
}

/// <param name="Regions">The fragments of each region, in the order in which the regions were given.</param>
/// <param name="Language">The language the text was read in, or null when a model for several languages was used.</param>
public sealed record OcrReading(IReadOnlyList<IReadOnlyList<OcrFragment>> Regions, Language? Language);

/// <summary>Reads the text inside regions of a page.</summary>
public interface IOcrService
{
    /// <param name="language">The language to read, or null to choose the best reading automatically.</param>
    OcrReading Read(
        PageImage page, IReadOnlyList<PixelBox> regions, Language? language, CancellationToken cancellationToken);

    /// <summary>Frees the memory of the loaded models. They are loaded again when they are needed.</summary>
    void ReleaseModels();
}
