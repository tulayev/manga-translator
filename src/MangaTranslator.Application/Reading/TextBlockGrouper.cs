using System.Text;
using System.Text.RegularExpressions;
using MangaTranslator.Application.Imaging;
using MangaTranslator.Domain.Projects;

namespace MangaTranslator.Application.Reading;

/// <summary>Joins the parts read on a page into blocks that each hold one utterance.</summary>
public static partial class TextBlockGrouper
{
    // Parts of one bubble belong together unless a clear gap separates them, as in two joined bubbles.
    private const double MaxGapInLetters = 1.5;

    /// <summary>Builds blocks in reading order from regions and what was read in them.</summary>
    public static IReadOnlyList<TextBlock> Group(
        IReadOnlyList<TextRegion> regions, IReadOnlyList<IReadOnlyList<OcrFragment>> readings, Language language)
    {
        var groups = new List<List<(TextRegion Region, IReadOnlyList<OcrFragment> Fragments)>>();
        foreach (var part in regions.Zip(readings))
        {
            var related = groups.Where(group => group.Exists(other => BelongTogether(part, other))).ToList();
            groups.RemoveAll(related.Contains);
            groups.Add([.. related.SelectMany(group => group), part]);
        }

        var blocks = groups.Select(group => CreateBlock(group, language)).ToList();
        return ReadingOrder.Sort(blocks, block => block.Box, language is Language.Japanese)
            .Select((block, index) => block with { Order = index + 1 })
            .ToList();
    }

    /// <summary>Puts fragments in reading order and joins them into running text.</summary>
    public static string JoinText(IEnumerable<OcrFragment> fragments, Language language)
    {
        var text = new StringBuilder();
        foreach (var part in fragments.Select(fragment => fragment.Text.Trim()).Where(part => part.Length > 0))
        {
            if (text.Length > 1 && part.Length > 0 && text[^1] == '-'
                && char.IsLetter(text[^2]) && char.IsLetter(part[0]))
            {
                text.Length--; // The word was only divided to fit the line.
            }
            else if (text.Length > 0 && language is not (Language.Japanese or Language.Chinese))
            {
                text.Append(' ');
            }

            text.Append(part);
        }

        // Reading often loses one of the small dots. Russian writes "?.." and "!.." with two on purpose.
        return Ellipsis().Replace(text.ToString(), "...");
    }

    private static TextBlock CreateBlock(
        List<(TextRegion Region, IReadOnlyList<OcrFragment> Fragments)> group, Language language)
    {
        var fragments = SortFragments([.. group.SelectMany(part => part.Fragments)]);
        var letters = fragments.Sum(fragment => fragment.Text.Length);
        return new TextBlock(
            Guid.CreateVersion7(),
            0,
            group.Exists(part => part.Region.Bubble is not null) ? TextRegionKind.InBubble : group[0].Region.Kind,
            PixelBox.Around(group.Select(part => part.Region.Box)),
            group[0].Region.Bubble,
            JoinText(fragments, language),
            group.Min(part => part.Region.Confidence),
            letters == 0 ? 0 : fragments.Sum(fragment => fragment.Confidence * fragment.Text.Length) / letters,
            fragments);
    }

    private static bool BelongTogether(
        (TextRegion Region, IReadOnlyList<OcrFragment> Fragments) first,
        (TextRegion Region, IReadOnlyList<OcrFragment> Fragments) second)
    {
        if (first.Region.Bubble is null || first.Region.Bubble != second.Region.Bubble)
        {
            return false;
        }

        var letterSizes = first.Fragments.Concat(second.Fragments)
            .Select(fragment => fragment.LetterSize)
            .Order()
            .ToList();
        return letterSizes.Count > 0
            && first.Region.Box.GapTo(second.Region.Box) <= letterSizes[letterSizes.Count / 2] * MaxGapInLetters;
    }

    private static List<OcrFragment> SortFragments(IReadOnlyList<OcrFragment> fragments)
    {
        var isVertical = fragments.Count(fragment => fragment.IsVertical) * 2 > fragments.Count;
        return isVertical
            ? [.. SortLines(fragments, box => (-box.Right, -box.X), box => box.Y)]
            : [.. SortLines(fragments, box => (box.Y, box.Bottom), box => box.X)];
    }

    /// <summary>Collects fragments whose centres share a line, then sorts inside each line.</summary>
    private static IEnumerable<OcrFragment> SortLines(
        IReadOnlyList<OcrFragment> fragments, Func<PixelBox, (int Start, int End)> across, Func<PixelBox, int> along)
    {
        var lines = new List<List<OcrFragment>>();
        foreach (var fragment in fragments.OrderBy(fragment => across(fragment.Box).Start + across(fragment.Box).End))
        {
            var (start, end) = across(fragment.Box);
            var line = lines.LastOrDefault();
            if (line is not null && across(line[0].Box) is var first
                && (start + end) / 2.0 >= first.Start && (start + end) / 2.0 < first.End)
            {
                line.Add(fragment);
            }
            else
            {
                lines.Add([fragment]);
            }
        }

        return lines.SelectMany(line => line.OrderBy(fragment => along(fragment.Box)));
    }

    [GeneratedRegex(@"(?<![?!.])\.{2,}")]
    private static partial Regex Ellipsis();
}
