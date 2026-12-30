using System.Runtime.InteropServices;
using MangaTranslator.Application.Imaging;
using SkiaSharp;

namespace MangaTranslator.Infrastructure.Imaging;

/// <summary>Conversions between the page type of the application and Skia.</summary>
internal static class SkiaImages
{
    public static SKImageInfo InfoFor(int width, int height) =>
        new(width, height, SKColorType.Rgba8888, SKAlphaType.Opaque);

    public static SKBitmap ToBitmap(this PageImage page)
    {
        var bitmap = new SKBitmap(InfoFor(page.Width, page.Height));
        Marshal.Copy(page.Pixels, 0, bitmap.GetPixels(), page.Pixels.Length);
        return bitmap;
    }

    /// <summary>Cuts out a part, which must lie inside the page.</summary>
    public static SKBitmap ToBitmap(this PageImage page, PixelBox box)
    {
        var bitmap = new SKBitmap(InfoFor(box.Width, box.Height));
        for (var row = 0; row < box.Height; row++)
        {
            Marshal.Copy(
                page.Pixels,
                (((box.Y + row) * page.Width) + box.X) * PageImage.BytesPerPixel,
                bitmap.GetPixels() + (row * bitmap.RowBytes),
                box.Width * PageImage.BytesPerPixel);
        }

        return bitmap;
    }

    /// <summary>Cuts out a part and enlarges it, which makes small lettering easier to read.</summary>
    public static SKBitmap ToBitmap(this PageImage page, PixelBox box, double scale)
    {
        using var part = page.ToBitmap(box);
        using var image = SKImage.FromBitmap(part);
        var enlarged = new SKBitmap(InfoFor((int)(box.Width * scale), (int)(box.Height * scale)));
        using var canvas = new SKCanvas(enlarged);
        canvas.DrawImage(
            image, SKRect.Create(enlarged.Width, enlarged.Height), new SKSamplingOptions(SKCubicResampler.Mitchell));
        return enlarged;
    }

    public static PageImage ToPageImage(this SKBitmap bitmap)
    {
        var pixels = new byte[bitmap.Width * bitmap.Height * PageImage.BytesPerPixel];
        Marshal.Copy(bitmap.GetPixels(), pixels, 0, pixels.Length);
        return new PageImage(bitmap.Width, bitmap.Height, pixels);
    }

    /// <summary>Resizes to a model's input size and writes the channels one after another.</summary>
    public static float[] ToModelInput(this SKBitmap bitmap, int size, Func<byte, float> normalize)
    {
        using var resized = new SKBitmap(InfoFor(size, size));
        using (var canvas = new SKCanvas(resized))
        using (var image = SKImage.FromBitmap(bitmap))
        {
            // Mipmaps keep thin strokes when a large page is made much smaller.
            canvas.DrawImage(
                image, SKRect.Create(size, size), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        }

        var pixels = resized.GetPixelSpan();
        var input = new float[3 * size * size];
        for (var index = 0; index < size * size; index++)
        {
            for (var channel = 0; channel < 3; channel++)
            {
                input[(channel * size * size) + index] = normalize(pixels[(index * PageImage.BytesPerPixel) + channel]);
            }
        }

        return input;
    }
}
