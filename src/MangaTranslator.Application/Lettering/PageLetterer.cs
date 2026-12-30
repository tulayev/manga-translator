using MangaTranslator.Application.Imaging;
using MangaTranslator.Application.Reading;

namespace MangaTranslator.Application.Lettering;

/// <summary>Sizes of new lettering.</summary>
public sealed class LetteringLimits
{
    public const string SectionName = "Lettering";

    /// <summary>The smallest font size in pixels on any page.</summary>
    public double MinFontSize { get; set; } = 10;

    /// <summary>The smallest font size relative to the shorter side of the page, so that large scans stay readable.</summary>
    public double MinFontSizeToPage { get; set; } = 0.011;

    /// <summary>The largest height of new letters relative to the original ones.</summary>
    public double MaxGrowth { get; set; } = 1.3;
}

/// <summary>What was done with one block.</summary>
/// <param name="Method">Null when the original stayed.</param>
public sealed record LetteredBlock(TextBlock Block, CleanupMethod? Method, double? FontSize, int? LineCount);

public sealed record LetteredPage(PageImage Image, IReadOnlyList<LetteredBlock> Blocks);

/// <summary>Replaces the original lettering of a page by the translations.</summary>
public sealed class PageLetterer(
    IImageCleanupService cleanup, ITranslatedTextRenderer renderer, LetteringLimits limits)
{
    private readonly TextFitter _fitter = new(renderer);

    public LetteredPage Letter(
        PageImage page, IReadOnlyList<TextBlock> blocks, CancellationToken cancellationToken)
    {
        // Fitting is decided for every block before anything is erased, so that a text without room keeps its original.
        var plans = new List<CleanupPlan>();
        var texts = new List<(FittedText Text, PixelColor Color)>();
        var results = new List<LetteredBlock>();
        foreach (var block in blocks)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (block.Translation is null)
            {
                results.Add(new LetteredBlock(block, null, null, null));
                continue;
            }

            var others = blocks.Where(other => other.Id != block.Id).ToList();
            var occupied = others.Select(other => other.Box).ToList();
            if (block.Bubble is null)
            {
                occupied.AddRange(others.Select(other => other.Bubble).OfType<PixelBox>());
            }

            var (plan, fitted, problem) = Prepare(page, block, occupied, cancellationToken);
            if (plan is null || fitted is null)
            {
                results.Add(new LetteredBlock(block.MarkForReview(problem), null, null, null));
                continue;
            }

            plans.Add(plan);
            texts.Add((fitted, plan.Background.IsDark ? PixelColor.White : PixelColor.Black));
            results.Add(new LetteredBlock(block, plan.Method, fitted.FontSize, fitted.Lines.Count));
        }

        return new LetteredPage(renderer.Draw(cleanup.Apply(page, plans), texts), results);
    }

    private (CleanupPlan? Plan, FittedText? Text, ReviewReason Problem) Prepare(
        PageImage page, TextBlock block, IReadOnlyList<PixelBox> occupied, CancellationToken cancellationToken)
    {
        var text = block.Translation!.ToUpperInvariant();
        if (!renderer.HasAllCharacters(text))
        {
            return (null, null, ReviewReason.MissingCharacter);
        }

        var assessment = cleanup.Assess(page, block, occupied);
        if (assessment.Plan is not { } plan)
        {
            return (null, null, assessment.Problem ?? ReviewReason.LetteringNotSeparable);
        }

        var minSize = Math.Max(limits.MinFontSize, Math.Min(page.Width, page.Height) * limits.MinFontSizeToPage);
        var maxSize = plan.LetterHeight * limits.MaxGrowth / renderer.CapitalHeight;
        var fitted = _fitter.Fit(text, plan.UsableArea, plan.Centers, minSize, maxSize, cancellationToken);
        return (plan, fitted, ReviewReason.TextDoesNotFit);
    }
}
