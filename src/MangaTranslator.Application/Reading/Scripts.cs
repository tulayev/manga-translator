namespace MangaTranslator.Application.Reading;

/// <summary>Number of letters in a text by writing system.</summary>
public readonly record struct ScriptCounts(int Latin, int Cyrillic, int Kana, int Hangul, int Han)
{
    public int Letters => Latin + Cyrillic + Kana + Hangul + Han;

    public int EastAsian => Kana + Hangul + Han;

    public static ScriptCounts Of(string text)
    {
        int latin = 0, cyrillic = 0, kana = 0, hangul = 0, han = 0;
        foreach (var character in text)
        {
            switch (character)
            {
                case 'ー' or '・' or '゠': // Also used for sounds and pauses, so they say nothing about the language.
                    break;
                case >= '\u3041' and <= '\u30FF' or >= '\uFF66' and <= '\uFF9D':
                    kana++;
                    break;
                case >= '\uAC00' and <= '\uD7A3' or >= '\u1100' and <= '\u11FF' or >= '\u3131' and <= '\u318E':
                    hangul++;
                    break;
                case >= '\u4E00' and <= '\u9FFF' or >= '\u3400' and <= '\u4DBF':
                    han++;
                    break;
                case >= '\u0400' and <= '\u052F':
                    cyrillic++;
                    break;
                case >= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '\u00C0' and <= '\u024F' and not ('×' or '÷'):
                    latin++;
                    break;
            }
        }

        return new ScriptCounts(latin, cyrillic, kana, hangul, han);
    }
}
