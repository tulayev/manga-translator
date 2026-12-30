using System.Text.RegularExpressions;

namespace MangaTranslator.Application.Translation;

/// <summary>Writes the Uzbek letters oʻ and gʻ and the separating apostrophe in one consistent way.</summary>
public static partial class UzbekSpelling
{
    public static string Normalize(string text) =>
        Separators().Replace(Letters().Replace(text, "$1ʻ"), "ʼ");

    // After o and g the sign forms a letter, unless it closes a quotation at the end of a word such as 'soʻz'.
    [GeneratedRegex(@"(?<=[\p{L}ʻ]|\b)([OoGg])[ʻʼ'‘’`´]")]
    private static partial Regex Letters();

    [GeneratedRegex(@"(?<=\p{L})(?<!ʻ)['‘’`´](?=\p{L})")]
    private static partial Regex Separators();
}
