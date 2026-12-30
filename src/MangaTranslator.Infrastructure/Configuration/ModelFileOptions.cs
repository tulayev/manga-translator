using System.ComponentModel.DataAnnotations;

namespace MangaTranslator.Infrastructure.Configuration;

/// <summary>Location of the detection and OCR model files.</summary>
public sealed class ModelFileOptions
{
    public const string SectionName = "Models";

    /// <summary>Folder holding <c>manifest.json</c> and the downloaded files. Relative paths start at the content root.</summary>
    [Required]
    public string RootPath { get; set; } = string.Empty;
}
