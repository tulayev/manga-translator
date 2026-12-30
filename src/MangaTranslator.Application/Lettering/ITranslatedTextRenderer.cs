using MangaTranslator.Application.Imaging;

namespace MangaTranslator.Application.Lettering;

/// <summary>Draws fitted text onto a cleaned page.</summary>
public interface ITranslatedTextRenderer : ITextMeasurer
{
    /// <summary>Returns a copy of the page with the texts drawn on it.</summary>
    PageImage Draw(PageImage page, IReadOnlyList<(FittedText Text, PixelColor Color)> texts);
}
