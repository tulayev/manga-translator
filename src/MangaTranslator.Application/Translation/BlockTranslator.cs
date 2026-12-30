using MangaTranslator.Application.Reading;
using MangaTranslator.Domain.Projects;
using Microsoft.Extensions.Logging;

namespace MangaTranslator.Application.Translation;

/// <summary>Translates the blocks of a page that need it.</summary>
public sealed class BlockTranslator(ITranslationService translationService, ILogger<BlockTranslator> logger)
{
    public const int MaxAttempts = 3;

    public async Task<IReadOnlyList<TextBlock>> TranslateAsync(
        IReadOnlyList<TextBlock> blocks, Language source, Language target, CancellationToken cancellationToken)
    {
        var context = blocks.Where(block => !block.NeedsReview).Select(block => block.SourceText).ToList();
        var translated = new List<TextBlock>(blocks.Count);
        foreach (var block in blocks)
        {
            translated.Add(NeedsTranslation(block, source, target, out var language)
                ? await TranslateAsync(block, language, target, context, cancellationToken)
                : block);
        }

        return translated;
    }

    private static bool NeedsTranslation(TextBlock block, Language source, Language target, out Language language)
    {
        var detected = SourceLanguageDetector.DetectBlock(block.SourceText, source);
        language = detected ?? source;
        return !block.NeedsReview && detected is not null && detected != target;
    }

    private async Task<TextBlock> TranslateAsync(
        TextBlock block, Language source, Language target, List<string> context, CancellationToken cancellationToken)
    {
        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            var answer = await translationService.TranslateAsync(
                new TranslationRequest(block.SourceText, source, target, context, attempt), cancellationToken);
            if (TranslationChecker.Accept(block.SourceText, answer, source, target) is { } translation)
            {
                return block with { Translation = translation };
            }

            // The text itself stays out of the log, because it belongs to the user.
            logger.LogWarning(
                "Translation of block {BlockId} was refused in attempt {Attempt} of {MaxAttempts}",
                block.Id, attempt, MaxAttempts);
        }

        return block.MarkForReview(ReviewReason.TranslationRefused);
    }
}
