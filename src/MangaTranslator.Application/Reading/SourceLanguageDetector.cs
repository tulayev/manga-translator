using System.Text.RegularExpressions;
using MangaTranslator.Domain.Projects;

namespace MangaTranslator.Application.Reading;

/// <param name="IsCertain">False when there was too little text, or nothing typical of one language.</param>
public sealed record LanguageGuess(Language? Language, bool IsCertain);

/// <summary>Recognises the language of a project from the writing systems and typical words of its texts.</summary>
public static partial class SourceLanguageDetector
{
    private const int MinAlphabetLetters = 10;
    private const int MinEastAsianLetters = 4;
    private const double MinKanaShare = 0.05;

    private static readonly HashSet<string> EnglishWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "the", "a", "an", "and", "or", "but", "you", "your", "i", "i'm", "it", "it's", "is", "are", "was", "be", "to",
        "of", "in", "on", "for", "with", "that", "this", "what", "who", "why", "how", "not", "don't", "can't", "no",
        "yes", "he", "she", "we", "they", "me", "my", "him", "her", "his", "do", "did", "have", "has", "will", "just",
        "so", "if", "at", "all", "there", "here", "go", "get", "out", "up", "come", "now", "like", "know", "think",
    };

    private static readonly HashSet<string> UzbekWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "va", "bu", "u", "men", "sen", "siz", "biz", "ular", "nima", "kim", "qanday", "nega", "yoʻq", "ha", "emas",
        "bilan", "uchun", "ham", "bor", "edi", "ekan", "kerak", "mumkin", "endi", "juda", "hech", "hali", "lekin",
        "ammo", "agar", "qani", "mana", "shu", "oʻsha", "meni", "seni", "menga", "senga", "mening", "sening", "hozir",
        "yaxshi", "bir", "deb", "kel", "qayerda", "qachon", "rahmat", "salom", "boʻldi", "keldi",
    };

    /// <summary>Recognises the main language of all texts of a project together.</summary>
    public static LanguageGuess Detect(IEnumerable<string> texts)
    {
        var text = string.Join('\n', texts);
        var counts = ScriptCounts.Of(text);
        var alphabetLetters = counts.Latin + counts.Cyrillic;

        if (counts.EastAsian >= MinEastAsianLetters && counts.EastAsian >= alphabetLetters)
        {
            return new LanguageGuess(DetectEastAsian(counts), true);
        }

        if (counts.Letters == 0)
        {
            return new LanguageGuess(null, false);
        }

        var hasEnoughText = alphabetLetters >= MinAlphabetLetters;
        if (counts.EastAsian > alphabetLetters)
        {
            return new LanguageGuess(DetectEastAsian(counts), false);
        }

        if (counts.Cyrillic > counts.Latin)
        {
            return new LanguageGuess(Language.Russian, hasEnoughText);
        }

        var uzbekScore = UzbekScore(text);
        return uzbekScore == 0
            ? new LanguageGuess(Language.English, false)
            : new LanguageGuess(uzbekScore > 0 ? Language.Uzbek : Language.English, hasEnoughText);
    }

    /// <summary>Recognises one text, falling back to the language of the project when both share an alphabet.</summary>
    public static Language? DetectBlock(string text, Language projectLanguage)
    {
        var counts = ScriptCounts.Of(text);
        if (counts.Letters == 0)
        {
            return null;
        }

        if (counts.EastAsian > counts.Latin + counts.Cyrillic)
        {
            return projectLanguage is Language.Japanese or Language.Chinese && counts.Hangul == 0
                ? projectLanguage
                : DetectEastAsian(counts);
        }

        if (counts.Cyrillic > counts.Latin)
        {
            return Language.Russian;
        }

        return UzbekScore(text) switch
        {
            > 0 => Language.Uzbek,
            < 0 => Language.English,
            _ => projectLanguage is Language.Uzbek ? Language.Uzbek : Language.English,
        };
    }

    private static Language DetectEastAsian(ScriptCounts counts)
    {
        if (counts.Hangul > counts.Kana + counts.Han)
        {
            return Language.Korean;
        }

        return counts.Kana > counts.EastAsian * MinKanaShare ? Language.Japanese : Language.Chinese;
    }

    /// <summary>Positive for Uzbek, negative for English, and zero without evidence.</summary>
    private static int UzbekScore(string text)
    {
        var normalized = Apostrophes().Replace(text, "'");
        var score = 0;
        foreach (Match match in Words().Matches(normalized))
        {
            var word = match.Value.Trim('\'');
            var isEnglish = EnglishWords.Contains(word);
            if (UzbekWords.Contains(UzbekLetters().Replace(word, "$1ʻ")))
            {
                score += 2;
            }
            else if (isEnglish)
            {
                score -= 2;
            }
            else if (UzbekPatterns().IsMatch(word))
            {
                score++;
            }
            else if (EnglishPatterns().IsMatch(word))
            {
                score--;
            }
        }

        return score;
    }

    [GeneratedRegex("[ʻʼ‘’`´]")]
    private static partial Regex Apostrophes();

    [GeneratedRegex(@"[\p{L}']+")]
    private static partial Regex Words();

    [GeneratedRegex("([og])'", RegexOptions.IgnoreCase)]
    private static partial Regex UzbekLetters();

    // O' and g' inside a word, q without u, and common endings.
    [GeneratedRegex("[og]'[a-z]|q(?!u)|(lar|ning|dan|moq|yap|mang|ingiz|imiz)$", RegexOptions.IgnoreCase)]
    private static partial Regex UzbekPatterns();

    [GeneratedRegex("w|th|ck|ee|ou|ea|c(?!h)|(ing|ed|ly)$|n't$|'(s|re|ll|ve|d|m)$", RegexOptions.IgnoreCase)]
    private static partial Regex EnglishPatterns();
}
