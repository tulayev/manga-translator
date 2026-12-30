using MangaTranslator.Application.Imaging;

namespace MangaTranslator.Application.Lettering;

/// <param name="CenterX">Horizontal middle of the line in page pixels.</param>
/// <param name="Baseline">The line the letters stand on, in page pixels.</param>
public sealed record FittedLine(string Text, double CenterX, double Baseline);

public sealed record FittedText(double FontSize, IReadOnlyList<FittedLine> Lines);

/// <summary>Finds the largest lettering that fits a freely shaped area.</summary>
public sealed class TextFitter(ITextMeasurer measurer)
{
    /// <summary>Distance between two lines, relative to the height of a capital letter.</summary>
    private const double LinePitch = 1.5;

    // Room for marks above letters, as in Й, and for tails below the line, as in Щ or a comma.
    private const double SpaceAbove = 0.3;
    private const double SpaceBelow = 0.25;
    private const double SizeStep = 0.5;

    /// <summary>Returns null when the text does not fit at <paramref name="minFontSize"/>, or has nothing to draw.</summary>
    /// <param name="centers">Possible middle points of the text. The first one wins when sizes are equal.</param>
    public FittedText? Fit(
        string text,
        PixelMask area,
        IReadOnlyList<(double X, double Y)> centers,
        double minFontSize,
        double maxFontSize,
        CancellationToken cancellationToken)
    {
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0)
        {
            return null;
        }

        // Words are divided only when no size works without it.
        foreach (var mayDivideWords in new[] { false, true })
        {
            for (var size = Math.Max(minFontSize, maxFontSize); size >= minFontSize; size -= SizeStep)
            {
                cancellationToken.ThrowIfCancellationRequested();
                foreach (var center in centers)
                {
                    if (FitAtSize(words, area, center, size, mayDivideWords) is { } fitted)
                    {
                        return fitted;
                    }
                }
            }
        }

        return null;
    }

    private FittedText? FitAtSize(
        string[] words, PixelMask area, (double X, double Y) center, double size, bool mayDivideWords)
    {
        var capitalHeight = measurer.CapitalHeight * size;
        var maxLines = (int)(area.Box.Height / (capitalHeight * LinePitch)) + 1;
        for (var lineCount = 1; lineCount <= maxLines; lineCount++)
        {
            var baselines = Baselines(center.Y, lineCount, capitalHeight);
            var widths = baselines
                .Select(baseline => AvailableWidth(area, center.X, baseline, capitalHeight) / size)
                .ToArray();
            if (widths.Contains(0))
            {
                return null; // The lines already reach beyond the area, and more of them reach further.
            }

            var lines = mayDivideWords ? FillWithDividedWords(words, widths) : FillEvenly(words, widths);
            if (lines is not null)
            {
                return new FittedText(
                    size, [.. lines.Zip(baselines, (line, baseline) => new FittedLine(line, center.X, baseline))]);
            }
        }

        return null;
    }

    private static double[] Baselines(double centerY, int lineCount, double capitalHeight)
    {
        var pitch = capitalHeight * LinePitch;
        var first = centerY + (capitalHeight / 2) - (pitch * (lineCount - 1) / 2);
        return [.. Enumerable.Range(0, lineCount).Select(line => first + (line * pitch))];
    }

    /// <summary>The width free on both sides of the middle over the full height of a line.</summary>
    private static double AvailableWidth(PixelMask area, double centerX, double baseline, double capitalHeight)
    {
        var top = (int)Math.Floor(baseline - (capitalHeight * (1 + SpaceAbove)));
        var bottom = (int)Math.Ceiling(baseline + (capitalHeight * SpaceBelow));
        var middle = (int)centerX;
        var reach = int.MaxValue;
        for (var y = top; y <= bottom; y++)
        {
            var rowReach = 0;
            while (rowReach < reach && area[middle - rowReach, y] && area[middle + rowReach, y])
            {
                rowReach++;
            }

            reach = Math.Min(reach, rowReach);
            if (reach == 0)
            {
                return 0;
            }
        }

        return 2.0 * (reach - 1);
    }

    /// <summary>Uses exactly the given number of lines and makes them as even as possible.</summary>
    private List<string>? FillEvenly(string[] words, double[] widths)
    {
        if (words.Length < widths.Length)
        {
            return null;
        }

        // cost[line, end]: the lowest sum of squared widths with the first `end` words on `line` lines.
        var cost = new double[widths.Length + 1, words.Length + 1];
        var starts = new int[widths.Length + 1, words.Length + 1];
        for (var line = 0; line <= widths.Length; line++)
        {
            for (var end = 0; end <= words.Length; end++)
            {
                cost[line, end] = double.PositiveInfinity;
            }
        }

        cost[0, 0] = 0;
        for (var line = 1; line <= widths.Length; line++)
        {
            for (var end = line; end <= words.Length; end++)
            {
                for (var start = end - 1; start >= line - 1; start--)
                {
                    var width = measurer.WidthOf(string.Join(' ', words[start..end]));
                    if (width > widths[line - 1])
                    {
                        break;
                    }

                    var total = cost[line - 1, start] + (width * width);
                    if (total < cost[line, end])
                    {
                        (cost[line, end], starts[line, end]) = (total, start);
                    }
                }
            }
        }

        if (double.IsPositiveInfinity(cost[widths.Length, words.Length]))
        {
            return null;
        }

        var lines = new List<string>();
        for (int line = widths.Length, end = words.Length; line > 0; end = starts[line, end], line--)
        {
            lines.Insert(0, string.Join(' ', words[starts[line, end]..end]));
        }

        return lines;
    }

    /// <summary>Fills line after line and divides a word only when it is too long for a whole line.</summary>
    private List<string>? FillWithDividedWords(string[] words, double[] widths)
    {
        var remaining = new Queue<string>(words);
        var lines = new List<string>();
        var current = string.Empty;
        var word = remaining.Dequeue();
        while (lines.Count < widths.Length)
        {
            var width = widths[lines.Count];
            var extended = current.Length == 0 ? word : $"{current} {word}";
            if (measurer.WidthOf(extended) <= width)
            {
                current = extended;
                if (!remaining.TryDequeue(out word!))
                {
                    lines.Add(current);
                    return lines.Count == widths.Length ? lines : null;
                }

                continue;
            }

            if (current.Length == 0)
            {
                var position = Hyphenation.Positions(word)
                    .LastOrDefault(position => measurer.WidthOf($"{word[..position]}-") <= width);
                if (position == 0)
                {
                    return null;
                }

                (current, word) = ($"{word[..position]}-", word[position..]);
            }

            lines.Add(current);
            current = string.Empty;
        }

        return null;
    }
}
