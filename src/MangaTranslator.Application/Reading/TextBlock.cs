using MangaTranslator.Application.Imaging;

namespace MangaTranslator.Application.Reading;

/// <summary>Why a person should look at a block. The original stays on the page in all of these cases.</summary>
public enum ReviewReason
{
    FoundWithLowConfidence,
    ReadWithLowConfidence,
    TranslationRefused,
    BackgroundNotPlain,
    LetteringNotSeparable,
    TextDoesNotFit,
    MissingCharacter,
}

/// <summary>Text that is read, translated and lettered as one unit.</summary>
/// <param name="Id">Stays the same through all later steps and edits.</param>
/// <param name="Order">Position in reading order, starting at 1.</param>
/// <param name="Box">The area of the original text.</param>
/// <param name="Bubble">The speech bubble around the text, when one was found.</param>
/// <param name="Fragments">The parts the block was made from, in reading order.</param>
public sealed record TextBlock(
    Guid Id,
    int Order,
    TextRegionKind Kind,
    PixelBox Box,
    PixelBox? Bubble,
    string SourceText,
    double DetectionConfidence,
    double ReadingConfidence,
    IReadOnlyList<OcrFragment> Fragments)
{
    public IReadOnlyList<ReviewReason> ReviewReasons { get; init; } = [];

    /// <summary>The text to draw, or null when the original stays.</summary>
    public string? Translation { get; init; }

    public bool NeedsReview => ReviewReasons.Count > 0;

    public TextBlock MarkForReview(ReviewReason reason) => this with
    {
        Translation = null,
        ReviewReasons = [.. ReviewReasons.Append(reason).Distinct()],
    };
}
