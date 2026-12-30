using System.Runtime.InteropServices;
using MangaTranslator.Application.Imaging;
using MangaTranslator.Infrastructure.Lettering;
using SkiaSharp;

namespace MangaTranslator.Tests.Shared;

/// <summary>Draws small manga-like pages, so that no copyrighted images are needed.</summary>
public sealed class DrawnPage : IDisposable
{
    private static readonly SKTypeface Lettering = SKTypeface.FromStream(
        typeof(SkiaTranslatedTextRenderer).Assembly.GetManifestResourceStream("Pangolin-Regular.ttf"));

    private readonly SKBitmap _bitmap;
    private readonly SKCanvas _canvas;

    public DrawnPage(int width, int height)
    {
        _bitmap = new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Opaque));
        _canvas = new SKCanvas(_bitmap);
        _canvas.Clear(SKColors.White);
    }

    public static SKTypeface? JapaneseFont { get; } = SKFontManager.Default.MatchCharacter('あ');

    /// <summary>Fills an area with slanted lines, like simple artwork.</summary>
    public DrawnPage Artwork(int left, int top, int right, int bottom)
    {
        using var paint = new SKPaint { Color = SKColors.Black, StrokeWidth = 2, IsAntialias = true };
        _canvas.Save();
        _canvas.ClipRect(new SKRect(left, top, right, bottom));
        for (var x = left - (bottom - top); x < right; x += 9)
        {
            _canvas.DrawLine(x, bottom, x + (bottom - top), top, paint);
        }

        _canvas.Restore();
        return this;
    }

    public DrawnPage Bubble(PixelBox box, bool isDark = false)
    {
        var oval = new SKRect(box.X, box.Y, box.Right, box.Bottom);
        using var fill = new SKPaint { Color = isDark ? SKColors.Black : SKColors.White, IsAntialias = true };
        using var border = new SKPaint
        {
            Color = SKColors.Black, Style = SKPaintStyle.Stroke, StrokeWidth = 3, IsAntialias = true,
        };
        _canvas.DrawOval(oval, fill);
        _canvas.DrawOval(oval, border);
        return this;
    }

    /// <summary>Draws centred lines and returns the area they take.</summary>
    public PixelBox Text(double centerX, double centerY, float size, params string[] lines)
    {
        using var font = new SKFont(Lettering, size);
        using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = true };
        var area = SKRect.Empty;
        for (var index = 0; index < lines.Length; index++)
        {
            font.MeasureText(lines[index], out var bounds);
            var x = (float)centerX - bounds.MidX;
            var y = (float)centerY + (size * 0.35f) + ((index - ((lines.Length - 1) / 2f)) * size * 1.15f);
            _canvas.DrawText(lines[index], x, y, font, paint);
            bounds.Offset(x, y);
            area = index == 0 ? bounds : SKRect.Union(area, bounds);
        }

        return PixelBox.FromEdges(
            (int)MathF.Floor(area.Left), (int)MathF.Floor(area.Top),
            (int)MathF.Ceiling(area.Right), (int)MathF.Ceiling(area.Bottom));
    }

    /// <summary>Draws vertical Japanese columns, the first one on the right.</summary>
    public DrawnPage VerticalText(float centerX, float top, float size, params string[] columns)
    {
        using var font = new SKFont(JapaneseFont, size);
        using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = true };
        for (var column = 0; column < columns.Length; column++)
        {
            var x = centerX + ((((columns.Length - 1) / 2f) - column) * size * 1.35f) - (size / 2);
            for (var index = 0; index < columns[column].Length; index++)
            {
                _canvas.DrawText(columns[column][index].ToString(), x, top + ((index + 0.9f) * size * 1.05f), font, paint);
            }
        }

        return this;
    }

    public PageImage ToPage()
    {
        _canvas.Flush();
        var pixels = new byte[_bitmap.Width * _bitmap.Height * PageImage.BytesPerPixel];
        Marshal.Copy(_bitmap.GetPixels(), pixels, 0, pixels.Length);
        return new PageImage(_bitmap.Width, _bitmap.Height, pixels);
    }

    public void Dispose()
    {
        _canvas.Dispose();
        _bitmap.Dispose();
    }
}
