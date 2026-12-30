namespace MangaTranslator.Application.Lettering;

/// <summary>Finds places where a word may be divided. Simple rules that work for English, Russian and Uzbek.</summary>
public static class Hyphenation
{
    private const int MinPartLength = 2;
    private const string Vowels = "AEIOUYАЕЁИОУЫЭЮЯ";
    private static readonly string[] Inseparable = ["SH", "CH", "NG", "TH", "PH", "CK", "QU"];

    /// <summary>Positions after which a hyphen may stand, in ascending order.</summary>
    public static IEnumerable<int> Positions(string word)
    {
        var upper = word.ToUpperInvariant();
        for (var position = MinPartLength; position <= upper.Length - MinPartLength; position++)
        {
            if (IsAllowed(upper, position))
            {
                yield return position;
            }
        }
    }

    private static bool IsAllowed(string word, int position)
    {
        var (before, after) = (word[position - 1], word[position]);
        return char.IsLetter(before)
            && char.IsLetter(word[position - 2])
            && char.IsLetter(after)
            && char.IsLetter(word[position + 1])
            && after is not ('Ь' or 'Ъ' or 'Й' or 'ʻ' or 'ʼ')
            && !Inseparable.Contains(word.Substring(position - 1, 2))
            && word[..position].Any(IsVowel)
            && word[position..].Any(IsVowel)
            // A consonant followed by a vowel begins the next part.
            && !(!IsVowel(before) && IsVowel(after));
    }

    private static bool IsVowel(char letter) => Vowels.Contains(letter);
}
