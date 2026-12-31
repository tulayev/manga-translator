using System.ComponentModel.DataAnnotations;

namespace MangaTranslator.Infrastructure.Configuration;

/// <summary>Connection to the local Ollama server and the translation models it must provide.</summary>
public sealed class OllamaOptions
{
    public const string SectionName = "Ollama";

    [Required]
    public Uri? BaseUrl { get; set; }

    /// <summary>The model for each target language code, such as <c>ru</c>.</summary>
    [MinLength(1)]
    public Dictionary<string, TranslationModelOptions> ModelsByTargetLanguage { get; set; } = [];

    /// <summary>Loading a model for the first time can take minutes.</summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>The wait before a model that crashed is started again.</summary>
    public TimeSpan RestartDelay { get; set; } = TimeSpan.FromSeconds(5);
}

public sealed class TranslationModelOptions
{
    [Required]
    public string Name { get; set; } = string.Empty;

    public PromptStyle PromptStyle { get; set; } = PromptStyle.General;

    /// <summary>Gives the other texts of the page to the model. Only the general style supports it.</summary>
    public bool UseContext { get; set; }
}

public enum PromptStyle
{
    /// <summary>An instruction that asks for a fixed JSON structure.</summary>
    General,

    /// <summary>One short sentence, for small models that are confused by longer instructions.</summary>
    Plain,

    /// <summary>The fixed format that TranslateGemma was trained with.</summary>
    TranslateGemma,
}
