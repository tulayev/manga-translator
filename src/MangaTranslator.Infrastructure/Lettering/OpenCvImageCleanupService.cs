using MangaTranslator.Application.Imaging;
using MangaTranslator.Application.Lettering;
using MangaTranslator.Application.Reading;
using OpenCvSharp;

namespace MangaTranslator.Infrastructure.Lettering;

/// <summary>Removes lettering from plain backgrounds by connected areas of colour, without any AI.</summary>
public sealed class OpenCvImageCleanupService : IImageCleanupService
{
    /// <summary>Largest difference per colour channel that still counts as background. Covers dirty scans and JPEG noise.</summary>
    private const int BackgroundTolerance = 48;

    private const double MaxBackgroundNoise = 12;
    private const double MaxForeignInk = 0.06;
    private const double MaxOpenBorder = 0.03;
    private const double MinInk = 0.005;
    private const double MaxInk = 0.65;
    private const double MarginToBubble = 0.05;
    private const int MinMargin = 3;
    private const double FreeTextGrowth = 0.35;

    public CleanupAssessment Assess(PageImage page, TextBlock block, IReadOnlyList<PixelBox> occupied)
    {
        var text = block.Box.Inflate(3, 3).Intersect(page.Bounds);
        if (block.Bubble is { } bubble)
        {
            var search = bubble.Union(text)
                .Inflate(6 + (bubble.Width / 25), 6 + (bubble.Height / 25))
                .Intersect(page.Bounds);
            using var inside = Examine(page, block, text, search);
            if (inside.OpenBorder <= MaxOpenBorder)
            {
                return inside.Problem is { } problem
                    ? CleanupAssessment.Impossible(problem)
                    : CleanupAssessment.Possible(PlanInBubble(inside, bubble, block.Box, occupied));
            }
        }

        // Without a closed border around it, the text keeps to its original place.
        var surroundings = text
            .Inflate((int)(text.Width * FreeTextGrowth) + 8, (int)(text.Height * FreeTextGrowth) + 8)
            .Intersect(page.Bounds);
        using var area = Examine(page, block, text, surroundings);
        return area.Problem is { } reason
            ? CleanupAssessment.Impossible(reason)
            : CleanupAssessment.Possible(PlanInOpenSpace(area, text, block.Box, occupied));
    }

    public PageImage Apply(PageImage page, IReadOnlyList<CleanupPlan> plans)
    {
        var result = page.Copy();
        foreach (var plan in plans)
        {
            var box = plan.Lettering.Box;
            for (var y = box.Y; y < box.Bottom; y++)
            {
                for (var x = box.X; x < box.Right; x++)
                {
                    if (plan.Lettering[x, y])
                    {
                        var index = ((y * page.Width) + x) * PageImage.BytesPerPixel;
                        result.Pixels[index] = plan.Background.Red;
                        result.Pixels[index + 1] = plan.Background.Green;
                        result.Pixels[index + 2] = plan.Background.Blue;
                    }
                }
            }
        }

        return result;
    }

    private static CleanupPlan PlanInBubble(
        Examination inside, PixelBox bubble, PixelBox text, IReadOnlyList<PixelBox> occupied)
    {
        var margin = Math.Max(MinMargin, (int)(Math.Min(bubble.Width, bubble.Height) * MarginToBubble));
        using var usable = Shrink(inside.Space, margin);
        var area = ToPageMask(usable, inside.Search, (x, y) => IsNearest(x, y, text, occupied));
        return CreatePlan(inside, area, [(text.CenterX, text.CenterY), CenterOf(area)]);
    }

    private static CleanupPlan PlanInOpenSpace(
        Examination area, PixelBox text, PixelBox original, IReadOnlyList<PixelBox> occupied)
    {
        // The text area grows side by side, as long as there is nothing but background.
        var limit = area.Search.Inflate(-MinMargin, -MinMargin);
        var box = text.Intersect(limit);
        for (var hasGrown = true; hasGrown;)
        {
            hasGrown = false;
            foreach (var (left, top, right, bottom) in new[] { (1, 0, 0, 0), (0, 1, 0, 0), (0, 0, 1, 0), (0, 0, 0, 1) })
            {
                var grown = PixelBox.FromEdges(box.X - left, box.Y - top, box.Right + right, box.Bottom + bottom);
                var strip = left == 1 ? new PixelBox(grown.X, grown.Y, 1, grown.Height)
                    : right == 1 ? new PixelBox(grown.Right - 1, grown.Y, 1, grown.Height)
                    : top == 1 ? new PixelBox(grown.X, grown.Y, grown.Width, 1)
                    : new PixelBox(grown.X, grown.Bottom - 1, grown.Width, 1);
                if (grown.Intersect(limit) == grown && IsFree(area, strip, original, occupied))
                {
                    (box, hasGrown) = (grown, true);
                }
            }
        }

        using var usable = Shrink(area.Space, MinMargin);
        var mask = ToPageMask(usable, area.Search, (x, y) => box.Contains(x, y) && IsNearest(x, y, original, occupied));
        return CreatePlan(area, mask, [(original.CenterX, original.CenterY), (box.CenterX, box.CenterY)]);
    }

    private static CleanupPlan CreatePlan(
        Examination area, PixelMask usable, IReadOnlyList<(double X, double Y)> centers) => new(
        CleanupMethod.PlainFill,
        ToPageMask(area.Lettering, area.Search, (_, _) => true),
        usable,
        area.Background,
        area.LetterHeight,
        centers);

    private static bool IsFree(Examination area, PixelBox strip, PixelBox text, IReadOnlyList<PixelBox> occupied)
    {
        for (var y = strip.Y; y < strip.Bottom; y++)
        {
            for (var x = strip.X; x < strip.Right; x++)
            {
                if (area.Space.At<byte>(y - area.Search.Y, x - area.Search.X) == 0
                    || !IsNearest(x, y, text, occupied))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static bool IsNearest(int x, int y, PixelBox text, IReadOnlyList<PixelBox> others)
    {
        var point = new PixelBox(x, y, 1, 1);
        var distance = SquaredDistance(point, text);
        return distance == 0 || others.All(other => SquaredDistance(point, other) > distance);
    }

    private static long SquaredDistance(PixelBox point, PixelBox box)
    {
        long horizontal = Math.Max(0, Math.Max(box.X - point.X, point.X - box.Right + 1));
        long vertical = Math.Max(0, Math.Max(box.Y - point.Y, point.Y - box.Bottom + 1));
        return (horizontal * horizontal) + (vertical * vertical);
    }

    /// <summary>Separates background, lettering and everything else around one text.</summary>
    private static Examination Examine(PageImage page, TextBlock block, PixelBox text, PixelBox search)
    {
        var background = FindBackground(page, text);
        using var backgroundMask = MarkBackground(page, search, background);
        var textInSearch = new Rect(text.X - search.X, text.Y - search.Y, text.Width, text.Height);
        var inside = LargestAreaIn(backgroundMask, textInSearch);
        var openBorder = ShareOfBorder(inside);

        // Letters are islands: they lie completely inside the background area.
        using var outside = new Mat();
        Cv2.BitwiseNot(inside, outside);
        using var labels = new Mat();
        using var stats = new Mat();
        using var centroids = new Mat();
        var count = Cv2.ConnectedComponentsWithStats(outside, labels, stats, centroids, PixelConnectivity.Connectivity8);
        var lettering = new Mat(outside.Size(), MatType.CV_8UC1, Scalar.Black);
        var heights = new List<int>();
        for (var label = 1; label < count; label++)
        {
            var island = new Rect(
                stats.At<int>(label, 0), stats.At<int>(label, 1), stats.At<int>(label, 2), stats.At<int>(label, 3));
            var touchesEdge = island.X == 0 || island.Y == 0
                || island.Right == search.Width || island.Bottom == search.Height;
            var covered = island & textInSearch;
            if (touchesEdge || covered.Width * covered.Height * 2 < island.Width * island.Height)
            {
                continue;
            }

            using var selected = new Mat();
            Cv2.Compare(labels, new Scalar(label), selected, CmpTypes.EQ);
            lettering.SetTo(Scalar.White, selected);
            heights.Add(island.Height);
        }

        var letterHeight = LetterHeight(heights, block);
        using var textBackground = new Mat(backgroundMask, textInSearch);
        using var textLettering = new Mat(lettering, textInSearch);
        using var ink = new Mat();
        Cv2.BitwiseNot(textBackground, ink);
        using var letterInk = new Mat();
        Cv2.BitwiseAnd(ink, textLettering, letterInk);
        var textArea = (double)textInSearch.Width * textInSearch.Height;
        var letterShare = Cv2.CountNonZero(letterInk) / textArea;
        var foreignShare = (Cv2.CountNonZero(ink) / textArea) - letterShare;

        // The soft edge of a letter is almost background-coloured, so it is included by widening the letters.
        var space = new Mat();
        Cv2.BitwiseOr(inside, lettering, space);
        inside.Dispose();
        var softEdge = Math.Max(2, (int)Math.Round(letterHeight * 0.12));
        using var kernel = Cv2.GetStructuringElement(MorphShapes.Ellipse, new Size((softEdge * 2) + 1, (softEdge * 2) + 1));
        var widened = new Mat();
        Cv2.Dilate(lettering, widened, kernel);
        Cv2.BitwiseAnd(widened, space, widened);
        lettering.Dispose();

        ReviewReason? problem = null;
        if (foreignShare > MaxForeignInk || NoiseOf(page, search, textInSearch, widened, background) > MaxBackgroundNoise
            || HasPattern(heights, letterHeight))
        {
            problem = ReviewReason.BackgroundNotPlain;
        }
        else if (letterShare is < MinInk or > MaxInk)
        {
            problem = ReviewReason.LetteringNotSeparable;
        }

        return new Examination(search, background, space, widened, letterHeight, openBorder, problem);
    }

    /// <summary>The most frequent brightness in the text area, with its middle colour.</summary>
    private static PixelColor FindBackground(PageImage page, PixelBox text)
    {
        const int BinSize = 16;
        var bins = new List<PixelColor>[256 / BinSize];
        for (var index = 0; index < bins.Length; index++)
        {
            bins[index] = [];
        }

        foreach (var color in ColorsIn(page, text))
        {
            bins[(color.Red + color.Green + color.Blue) / 3 / BinSize].Add(color);
        }

        var most = bins.MaxBy(bin => bin.Count)!;
        byte Middle(Func<PixelColor, byte> channel) => most.Select(channel).Order().ElementAt(most.Count / 2);
        return new PixelColor(Middle(color => color.Red), Middle(color => color.Green), Middle(color => color.Blue));
    }

    private static IEnumerable<PixelColor> ColorsIn(PageImage page, PixelBox box)
    {
        for (var y = box.Y; y < box.Bottom; y++)
        {
            for (var x = box.X; x < box.Right; x++)
            {
                yield return ColorAt(page, x, y);
            }
        }
    }

    private static PixelColor ColorAt(PageImage page, int x, int y)
    {
        var index = ((y * page.Width) + x) * PageImage.BytesPerPixel;
        return new PixelColor(page.Pixels[index], page.Pixels[index + 1], page.Pixels[index + 2]);
    }

    private static int Difference(PixelColor first, PixelColor second) => Math.Max(
        Math.Abs(first.Red - second.Red),
        Math.Max(Math.Abs(first.Green - second.Green), Math.Abs(first.Blue - second.Blue)));

    private static Mat MarkBackground(PageImage page, PixelBox search, PixelColor background)
    {
        var mask = new Mat(search.Height, search.Width, MatType.CV_8UC1, Scalar.Black);
        for (var y = 0; y < search.Height; y++)
        {
            for (var x = 0; x < search.Width; x++)
            {
                if (Difference(ColorAt(page, search.X + x, search.Y + y), background) <= BackgroundTolerance)
                {
                    mask.At<byte>(y, x) = 255;
                }
            }
        }

        return mask;
    }

    /// <summary>The connected background area that covers most of the text area.</summary>
    private static Mat LargestAreaIn(Mat backgroundMask, Rect text)
    {
        using var labels = new Mat();
        var count = Cv2.ConnectedComponents(backgroundMask, labels, PixelConnectivity.Connectivity4);
        var sizes = new int[count];
        for (var y = text.Top; y < text.Bottom; y++)
        {
            for (var x = text.Left; x < text.Right; x++)
            {
                sizes[labels.At<int>(y, x)]++;
            }
        }

        sizes[0] = 0; // Label 0 is everything that is not background.
        var area = new Mat();
        Cv2.Compare(labels, new Scalar(Math.Max(1, Array.IndexOf(sizes, sizes.Max()))), area, CmpTypes.EQ);
        return area;
    }

    private static double ShareOfBorder(Mat area)
    {
        using var top = area.Row(0);
        using var bottom = area.Row(area.Rows - 1);
        using var left = area.Col(0);
        using var right = area.Col(area.Cols - 1);
        return new[] { top, bottom, left, right }.Sum(side => Cv2.CountNonZero(side)) / (2.0 * (area.Rows + area.Cols));
    }

    /// <summary>Typical height of the letters. Dots, commas and letters that touch each other are left out.</summary>
    private static double LetterHeight(List<int> heights, TextBlock block)
    {
        var letterSizes = block.Fragments.Select(fragment => fragment.LetterSize).Order().ToList();
        var letterSize = letterSizes.Count == 0 ? double.MaxValue : letterSizes[letterSizes.Count / 2];
        var candidates = heights.Where(height => height <= letterSize * 1.1).Order().ToList();
        if (candidates.Count == 0)
        {
            return letterSizes.Count == 0 ? 0 : letterSize * 0.7;
        }

        var letters = candidates.Where(height => height >= candidates[^1] * 0.5).ToList();
        return letters[letters.Count * 3 / 4];
    }

    /// <summary>Printed grey consists of many dots much smaller than letters.</summary>
    private static bool HasPattern(List<int> heights, double letterHeight)
    {
        var dots = heights.Count(height => height < letterHeight * 0.12);
        return dots > 20 && dots > (heights.Count - dots) * 2;
    }

    private static double NoiseOf(PageImage page, PixelBox search, Rect text, Mat lettering, PixelColor background)
    {
        double sum = 0;
        long count = 0;
        for (var y = text.Top; y < text.Bottom; y++)
        {
            for (var x = text.Left; x < text.Right; x++)
            {
                var difference = Difference(ColorAt(page, search.X + x, search.Y + y), background);
                if (lettering.At<byte>(y, x) == 0 && difference <= BackgroundTolerance)
                {
                    sum += difference * difference;
                    count++;
                }
            }
        }

        return count == 0 ? 0 : Math.Sqrt(sum / count);
    }

    private static Mat Shrink(Mat area, int margin)
    {
        using var kernel = Cv2.GetStructuringElement(MorphShapes.Ellipse, new Size((margin * 2) + 1, (margin * 2) + 1));
        var result = new Mat();
        Cv2.Erode(area, result, kernel, borderType: BorderTypes.Constant, borderValue: Scalar.Black);
        return result;
    }

    private static PixelMask ToPageMask(Mat mask, PixelBox search, Func<int, int, bool> isIncluded)
    {
        var result = new PixelMask(search);
        for (var y = search.Y; y < search.Bottom; y++)
        {
            for (var x = search.X; x < search.Right; x++)
            {
                result[x, y] = mask.At<byte>(y - search.Y, x - search.X) != 0 && isIncluded(x, y);
            }
        }

        return result;
    }

    private static (double X, double Y) CenterOf(PixelMask area)
    {
        double sumX = 0, sumY = 0;
        long count = 0;
        for (var y = area.Box.Y; y < area.Box.Bottom; y++)
        {
            for (var x = area.Box.X; x < area.Box.Right; x++)
            {
                if (area[x, y])
                {
                    (sumX, sumY, count) = (sumX + x, sumY + y, count + 1);
                }
            }
        }

        return count == 0 ? (area.Box.CenterX, area.Box.CenterY) : (sumX / count, sumY / count);
    }

    /// <param name="Space">Background and lettering together, without artwork.</param>
    /// <param name="OpenBorder">Share of the searched border that the background reaches. Zero inside a closed bubble.</param>
    private sealed record Examination(
        PixelBox Search,
        PixelColor Background,
        Mat Space,
        Mat Lettering,
        double LetterHeight,
        double OpenBorder,
        ReviewReason? Problem) : IDisposable
    {
        public void Dispose()
        {
            Space.Dispose();
            Lettering.Dispose();
        }
    }
}
