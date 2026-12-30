namespace MangaTranslator.Domain.Projects;

public enum Language
{
    English,
    Russian,
    Uzbek,
    Japanese,
    Korean,
    Chinese,
}

/// <summary>Language codes and the languages the product can translate from and to.</summary>
public static class Languages
{
    private static readonly Dictionary<string, Language> ByCode = new(StringComparer.OrdinalIgnoreCase)
    {
        ["en"] = Language.English,
        ["ru"] = Language.Russian,
        ["uz"] = Language.Uzbek,
        ["ja"] = Language.Japanese,
        ["ko"] = Language.Korean,
        ["zh"] = Language.Chinese,
    };

    public static bool IsTarget(Language language) =>
        language is Language.English or Language.Russian or Language.Uzbek;

    public static string ToCode(this Language language) =>
        ByCode.Single(pair => pair.Value == language).Key;

    public static Language? FromCode(string? code) =>
        code is not null && ByCode.TryGetValue(code, out var language) ? language : null;
}
