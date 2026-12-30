namespace MangaTranslator.Application.Projects;

/// <summary>Orders paths folder by folder and compares numbers by value, so that page 2 comes before page 10.</summary>
public sealed class NaturalPathComparer : IComparer<string>
{
    public static readonly NaturalPathComparer Instance = new();

    private static readonly char[] Separators = ['/', '\\'];

    public int Compare(string? x, string? y)
    {
        var left = (x ?? string.Empty).Split(Separators);
        var right = (y ?? string.Empty).Split(Separators);

        for (var index = 0; index < Math.Min(left.Length, right.Length); index++)
        {
            var result = CompareSegments(left[index], right[index]);
            if (result != 0)
            {
                return result;
            }
        }

        var byDepth = left.Length.CompareTo(right.Length);
        return byDepth != 0 ? byDepth : string.CompareOrdinal(x, y);
    }

    private static int CompareSegments(ReadOnlySpan<char> left, ReadOnlySpan<char> right)
    {
        while (!left.IsEmpty && !right.IsEmpty)
        {
            int result;
            if (char.IsAsciiDigit(left[0]) && char.IsAsciiDigit(right[0]))
            {
                result = CompareNumbers(TakeNumber(ref left), TakeNumber(ref right));
            }
            else
            {
                result = char.ToUpperInvariant(left[0]).CompareTo(char.ToUpperInvariant(right[0]));
                left = left[1..];
                right = right[1..];
            }

            if (result != 0)
            {
                return result;
            }
        }

        return left.Length.CompareTo(right.Length);
    }

    private static ReadOnlySpan<char> TakeNumber(ref ReadOnlySpan<char> text)
    {
        var length = text.IndexOfAnyExceptInRange('0', '9');
        var number = length < 0 ? text : text[..length];
        text = text[number.Length..];
        return number.TrimStart('0');
    }

    // Without leading zeros, a longer number is larger. This also avoids overflow on very long digit runs.
    private static int CompareNumbers(ReadOnlySpan<char> left, ReadOnlySpan<char> right) =>
        left.Length != right.Length ? left.Length.CompareTo(right.Length) : left.SequenceCompareTo(right);
}
