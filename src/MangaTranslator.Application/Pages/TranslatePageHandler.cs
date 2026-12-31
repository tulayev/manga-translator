using System.Diagnostics;
using MangaTranslator.Application.Imaging;
using MangaTranslator.Application.Lettering;
using MangaTranslator.Application.Reading;
using MangaTranslator.Application.Translation;
using MangaTranslator.Domain.Projects;
using Microsoft.Extensions.Logging;

namespace MangaTranslator.Application.Pages;

/// <summary>Time spent in each stage of a page.</summary>
public sealed record StageTimes(TimeSpan Reading, TimeSpan Translating, TimeSpan Lettering);

/// <param name="Source">The language of the page, or null when it has no readable text.</param>
public sealed record TranslatedPage(
    PageImage Image, Language? Source, bool IsSourceCertain, IReadOnlyList<LetteredBlock> Blocks, StageTimes Times);

/// <summary>Turns a page into the same page in another language.</summary>
public sealed class TranslatePageHandler(
    PageReader reader, BlockTranslator translator, PageLetterer letterer, ILogger<TranslatePageHandler> logger)
{
    /// <param name="source">The source language, or null to recognise it from the page.</param>
    /// <exception cref="TranslationUnavailableException">The translation model cannot be used. Nothing was produced.</exception>
    public async Task<TranslatedPage> HandleAsync(
        PageImage page, Language? source, Language target, CancellationToken cancellationToken)
    {
        if (!Languages.IsTarget(target))
        {
            throw new ArgumentOutOfRangeException(nameof(target), target, "The language is not a target language.");
        }

        var clock = Stopwatch.StartNew();
        var reading = reader.Read(page, source, cancellationToken);
        var guess = source is null
            ? SourceLanguageDetector.Detect(reading.Texts)
            : new LanguageGuess(source, true);
        var blocks = reader.CreateBlocks(page, reading, guess.Language ?? Language.English, cancellationToken);

        // On a computer with 16 GB, the translation model may fail to start while the reading models are still loaded.
        reader.ReleaseModels();
        var readingTime = clock.Elapsed;

        clock.Restart();
        if (guess.Language is { } language)
        {
            blocks = await translator.TranslateAsync(blocks, language, target, cancellationToken);
        }

        var translatingTime = clock.Elapsed;

        clock.Restart();
        var lettered = letterer.Letter(page, blocks, cancellationToken);
        var times = new StageTimes(readingTime, translatingTime, clock.Elapsed);
        logger.LogInformation(
            "Page finished with {BlockCount} blocks, {ReviewCount} for review, in {ReadingMs} + {TranslatingMs} + {LetteringMs} ms",
            lettered.Blocks.Count,
            lettered.Blocks.Count(result => result.Block.NeedsReview),
            (long)times.Reading.TotalMilliseconds,
            (long)times.Translating.TotalMilliseconds,
            (long)times.Lettering.TotalMilliseconds);
        return new TranslatedPage(lettered.Image, guess.Language, guess.IsCertain, lettered.Blocks, times);
    }
}
