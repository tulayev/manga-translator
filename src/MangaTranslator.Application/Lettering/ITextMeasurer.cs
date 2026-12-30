namespace MangaTranslator.Application.Lettering;

/// <summary>Sizes of the lettering font, relative to a font size of 1.</summary>
public interface ITextMeasurer
{
    double CapitalHeight { get; }

    double WidthOf(string text);

    bool HasAllCharacters(string text);
}
