using System.ComponentModel.DataAnnotations;

namespace MangaTranslator.Infrastructure.Configuration;

/// <summary>Connection to the local Ollama server and the translation models it must provide.</summary>
public sealed class OllamaOptions
{
    public const string SectionName = "Ollama";

    [Required]
    public Uri? BaseUrl { get; set; }

    /// <summary>Model name for each target language code, such as <c>ru</c>.</summary>
    [MinLength(1)]
    public Dictionary<string, string> ModelsByTargetLanguage { get; set; } = [];
}
