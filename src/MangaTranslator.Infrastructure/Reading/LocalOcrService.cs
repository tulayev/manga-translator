using MangaTranslator.Application.Imaging;
using MangaTranslator.Application.Reading;
using MangaTranslator.Domain.Projects;

namespace MangaTranslator.Infrastructure.Reading;

/// <summary>Sends Japanese to the manga model and everything else to the general one.</summary>
public sealed class LocalOcrService(GeneralTextReader generalReader, JapaneseTextReader japaneseReader) : IOcrService
{
    private const int MaxSampleRegions = 4;
    private const double MinKanaShare = 0.2;

    // One language for each general model. Uzbek stands for all languages with Latin letters.
    private static readonly Language[] Candidates =
        [Language.Uzbek, Language.Russian, Language.Korean, Language.Chinese, Language.Japanese];

    public OcrReading Read(
        PageImage page, IReadOnlyList<PixelBox> regions, Language? language, CancellationToken cancellationToken)
    {
        var readAs = language ?? ChooseLanguage(page, regions, cancellationToken);
        return new OcrReading(ReadAs(page, regions, readAs, cancellationToken), language ?? OnlyLanguageOf(readAs));
    }

    public void ReleaseModels()
    {
        generalReader.ReleaseModels();
        japaneseReader.ReleaseModels();
    }

    /// <summary>Reads a few regions with every model. A model that does not know the letters is much less sure.</summary>
    private Language ChooseLanguage(PageImage page, IReadOnlyList<PixelBox> regions, CancellationToken cancellationToken)
    {
        var sample = regions.OrderByDescending(region => region.Area).Take(MaxSampleRegions).ToList();
        return Candidates.MaxBy(candidate =>
            Confidence(candidate, [.. ReadAs(page, sample, candidate, cancellationToken).SelectMany(region => region)]));
    }

    private static double Confidence(Language candidate, List<OcrFragment> fragments)
    {
        var text = string.Concat(fragments.Select(fragment => fragment.Text));
        var scripts = ScriptCounts.Of(text);

        // The Japanese model invents plausible text for other languages, but hardly any Japanese syllables.
        var isImplausible = candidate is Language.Japanese && scripts.Kana < scripts.Letters * MinKanaShare;
        return scripts.Letters == 0 || isImplausible
            ? 0
            : fragments.Sum(fragment => fragment.Confidence * fragment.Text.Length) / text.Length;
    }

    /// <summary>The Latin and Chinese models read several languages, so their use does not tell which one it is.</summary>
    private static Language? OnlyLanguageOf(Language readAs) =>
        readAs is Language.Uzbek or Language.Chinese ? null : readAs;

    private IReadOnlyList<IReadOnlyList<OcrFragment>> ReadAs(
        PageImage page, IReadOnlyList<PixelBox> regions, Language language, CancellationToken cancellationToken) =>
        language is Language.Japanese
            ? [.. regions.Select(region => japaneseReader.Read(page, region, cancellationToken) is { } text
                ? new[] { text }
                : [])]
            : generalReader.Read(page, regions, language, cancellationToken);
}
