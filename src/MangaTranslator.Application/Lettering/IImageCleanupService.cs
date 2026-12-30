using MangaTranslator.Application.Imaging;
using MangaTranslator.Application.Reading;

namespace MangaTranslator.Application.Lettering;

public enum CleanupMethod
{
    PlainFill,
}

/// <summary>How the lettering of one block can be removed, and where its translation may go.</summary>
/// <param name="Lettering">The pixels to replace.</param>
/// <param name="UsableArea">Where new text may be drawn, with margins already taken off.</param>
/// <param name="LetterHeight">Typical height of the original letters.</param>
public sealed record CleanupPlan(
    CleanupMethod Method,
    PixelMask Lettering,
    PixelMask UsableArea,
    PixelColor Background,
    double LetterHeight,
    IReadOnlyList<(double X, double Y)> Centers);

/// <summary>Either a plan or the reason why the original must stay.</summary>
public sealed record CleanupAssessment(CleanupPlan? Plan, ReviewReason? Problem)
{
    public static CleanupAssessment Possible(CleanupPlan plan) => new(plan, null);

    public static CleanupAssessment Impossible(ReviewReason reason) => new(null, reason);
}

/// <summary>Removes original lettering without touching the artwork.</summary>
public interface IImageCleanupService
{
    /// <summary>Examines one block without changing the page.</summary>
    /// <param name="occupied">Areas of other texts. The space between two texts goes to the nearer one.</param>
    CleanupAssessment Assess(PageImage page, TextBlock block, IReadOnlyList<PixelBox> occupied);

    /// <summary>Returns a copy of the page with the planned lettering removed.</summary>
    PageImage Apply(PageImage page, IReadOnlyList<CleanupPlan> plans);
}
