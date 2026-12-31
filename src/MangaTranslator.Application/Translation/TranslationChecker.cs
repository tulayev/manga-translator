using System.Text.RegularExpressions;
using MangaTranslator.Application.Reading;
using MangaTranslator.Domain.Projects;

namespace MangaTranslator.Application.Translation;

/// <summary>Decides whether the answer of a model can be used as a translation.</summary>
public static partial class TranslationChecker
{
    private const int MaxLengthFactor = 4;

    // One Japanese or Chinese character often stands for a whole word.
    private const int MaxLengthFactorForEastAsian = 10;
    private const int MaxLengthAllowance = 20;
    private const double MinShareInTargetAlphabet = 0.7;

    private static readonly (char Open, char Close)[] Quotes = [('"', '"'), ('“', '”'), ('«', '»'), ('„', '“'), ('「', '」')];

    /// <summary>Returns the cleaned translation, or null when the answer is unusable.</summary>
    public static string? Accept(string source, string answer, Language sourceLanguage, Language targetLanguage)
    {
        var text = RemoveAddedQuotes(source, answer.Trim());
        if (text.Contains("\n\n", StringComparison.Ordinal) || Explanations().IsMatch(text)
            || (StuckRepetition().IsMatch(text) && !SourceRepetition().IsMatch(source))
            || (CodeCharacters().IsMatch(text) && !CodeCharacters().IsMatch(source)))
        {
            return null;
        }

        text = Whitespace().Replace(text, " ");
        if (targetLanguage is Language.Uzbek)
        {
            text = UzbekSpelling.Normalize(text);
        }

        var isUsable = IsInAlphabet(text, targetLanguage)
            && text.Length <= MaxLength(source, sourceLanguage)
            && !string.Equals(LettersOf(text), LettersOf(source), StringComparison.OrdinalIgnoreCase);
        return isUsable ? text : null;
    }

    private static int MaxLength(string source, Language sourceLanguage) =>
        MaxLengthAllowance + (source.Length * (sourceLanguage is Language.Japanese or Language.Chinese or Language.Korean
            ? MaxLengthFactorForEastAsian
            : MaxLengthFactor));

    private static bool IsInAlphabet(string text, Language targetLanguage)
    {
        var counts = ScriptCounts.Of(text);
        return targetLanguage switch
        {
            // Latin abbreviations such as "OK" may stand in a Russian sentence, but not inside a Russian word.
            Language.Russian => counts.EastAsian == 0
                && counts.Cyrillic > 0
                && counts.Cyrillic >= counts.Letters * MinShareInTargetAlphabet
                && !MixedWords().IsMatch(text),
            Language.Uzbek => counts.Latin > 0 && counts.Latin == counts.Letters && !ForeignToUzbek().IsMatch(text),
            _ => counts.Latin > 0 && counts.Latin == counts.Letters,
        };
    }

    private static string RemoveAddedQuotes(string source, string text)
    {
        foreach (var (open, close) in Quotes)
        {
            if (text.Length > 2 && text[0] == open && text[^1] == close
                && text.IndexOf(close, 1) == text.Length - 1 && !source.Contains(open))
            {
                return text[1..^1].Trim();
            }
        }

        return text;
    }

    // Without the Uzbek signs ʻ and ʼ, because spelling them differently does not make a text translated.
    private static string LettersOf(string text) => string.Concat(text.Where(character =>
        char.IsLetter(character) && !char.IsBetween(character, '\u02B0', '\u02FF')));

    // A model that is stuck writes the same words until its answer is cut off.
    [GeneratedRegex(@"(?<!\w)(\w[^\n]{0,40}?)(?:\W*\s\W*\1){4,}(?!\w)", RegexOptions.IgnoreCase)]
    private static partial Regex StuckRepetition();

    [GeneratedRegex(@"(?<!\w)(\w[^\n]{0,40}?)(?:\W*\s\W*\1){2,}(?!\w)", RegexOptions.IgnoreCase)]
    private static partial Regex SourceRepetition();

    [GeneratedRegex(@"[{}<>\[\]=\\]|```")]
    private static partial Regex CodeCharacters();

    [GeneratedRegex(@"[A-Za-z][\u0400-\u04FF]|[\u0400-\u04FF][A-Za-z]")]
    private static partial Regex MixedWords();

    // The modern alphabet has no letters with marks. They come from Turkish or from older spellings.
    [GeneratedRegex(@"[\u00C0-\u024F]")]
    private static partial Regex ForeignToUzbek();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    [GeneratedRegex(
        @"^\W*(sure[,!.]? (here|i)|here('s| is| are) (the|a|your) |(note|translation|explanation|english|russian|uzbek|перевод|примечание|tarjima|izoh)\s*:)|\n\W*(note|explanation|примечание|izoh)\s*:|\*\*",
        RegexOptions.IgnoreCase)]
    private static partial Regex Explanations();
}
