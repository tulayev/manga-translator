using MangaTranslator.Application.Imaging;
using MangaTranslator.Domain.Projects;

namespace MangaTranslator.Application.Reading;

/// <summary>Limits below which a block is left for a person to check.</summary>
public sealed class ReadingLimits
{
    public const string SectionName = "Reading";

    public double MinDetectionConfidence { get; set; } = 0.5;

    public double MinReadingConfidence { get; set; } = 0.6;
}

/// <summary>What was found on a page in the first pass.</summary>
public sealed record PageReading(IReadOnlyList<TextRegion> Regions, OcrReading Text)
{
    public IEnumerable<string> Texts => Text.Regions.SelectMany(region => region.Select(fragment => fragment.Text));
}

/// <summary>Finds and reads the text of a page.</summary>
public sealed class PageReader(ITextRegionDetector detector, IOcrService ocr, ReadingLimits limits)
{
    /// <summary>First pass: finds the text. The language of the project is recognised from the results of all pages.</summary>
    public PageReading Read(PageImage page, Language? language, CancellationToken cancellationToken)
    {
        var regions = detector.Detect(page, cancellationToken);
        var text = regions.Count == 0
            ? new OcrReading([], language)
            : ocr.Read(page, [.. regions.Select(region => region.Box)], language, cancellationToken);
        return new PageReading(regions, text);
    }

    /// <summary>Second pass: forms blocks and marks the doubtful ones.</summary>
    public IReadOnlyList<TextBlock> CreateBlocks(
        PageImage page, PageReading reading, Language language, CancellationToken cancellationToken)
    {
        var text = reading.Text;
        if (text.Language != language && reading.Regions.Count > 0)
        {
            // The first reading only had to recognise the language. The model made for it reads more accurately.
            text = ocr.Read(page, [.. reading.Regions.Select(region => region.Box)], language, cancellationToken);
        }

        var blocks = TextBlockGrouper.Group(reading.Regions, text.Regions, language);
        return [.. blocks.Select(MarkDoubtful)];
    }

    /// <summary>Makes room for the translation model. Reading another page loads the models again.</summary>
    public void ReleaseModels()
    {
        detector.ReleaseModels();
        ocr.ReleaseModels();
    }

    private TextBlock MarkDoubtful(TextBlock block)
    {
        if (block.DetectionConfidence < limits.MinDetectionConfidence)
        {
            block = block.MarkForReview(ReviewReason.FoundWithLowConfidence);
        }

        return block.ReadingConfidence < limits.MinReadingConfidence || block.SourceText.Length == 0
            ? block.MarkForReview(ReviewReason.ReadWithLowConfidence)
            : block;
    }
}
