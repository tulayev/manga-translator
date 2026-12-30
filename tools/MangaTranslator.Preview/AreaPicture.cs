using MangaTranslator.Application.Imaging;
using MangaTranslator.Application.Pages;

namespace MangaTranslator.Preview;

/// <summary>Shows what was found: bubbles in blue, translated texts in green and texts for review in red.</summary>
internal static class AreaPicture
{
    private const int LineWidth = 2;

    public static PageImage Draw(PageImage page, TranslatedPage result)
    {
        var picture = page.Copy();
        foreach (var block in result.Blocks.Select(lettered => lettered.Block))
        {
            if (block.Bubble is { } bubble)
            {
                DrawFrame(picture, bubble, new PixelColor(40, 90, 230));
            }

            DrawFrame(picture, block.Box, block.NeedsReview ? new PixelColor(220, 30, 30) : new PixelColor(20, 160, 60));
        }

        return picture;
    }

    private static void DrawFrame(PageImage page, PixelBox box, PixelColor color)
    {
        var inner = box.Inflate(-LineWidth, -LineWidth);
        for (var y = box.Y; y < box.Bottom; y++)
        {
            for (var x = box.X; x < box.Right; x++)
            {
                if (inner.Contains(x, y))
                {
                    continue;
                }

                var index = ((y * page.Width) + x) * PageImage.BytesPerPixel;
                (page.Pixels[index], page.Pixels[index + 1], page.Pixels[index + 2]) = (color.Red, color.Green, color.Blue);
            }
        }
    }
}
