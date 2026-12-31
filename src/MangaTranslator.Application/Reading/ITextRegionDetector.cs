using MangaTranslator.Application.Imaging;

namespace MangaTranslator.Application.Reading;

public enum TextRegionKind
{
    InBubble,
    Free,
}

/// <param name="Bubble">The speech bubble around the text, when one was found.</param>
public sealed record TextRegion(TextRegionKind Kind, PixelBox Box, double Confidence, PixelBox? Bubble);

/// <summary>Finds the places on a page that contain text.</summary>
public interface ITextRegionDetector
{
    IReadOnlyList<TextRegion> Detect(PageImage page, CancellationToken cancellationToken);

    /// <summary>Frees the memory of the loaded models. They are loaded again when they are needed.</summary>
    void ReleaseModels();
}
