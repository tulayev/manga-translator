using MangaTranslator.Application.Imaging;
using MangaTranslator.Application.Lettering;
using MangaTranslator.Infrastructure.Imaging;
using SkiaSharp;
using SkiaSharp.HarfBuzz;

namespace MangaTranslator.Infrastructure.Lettering;

/// <summary>Measures and draws text with the bundled font, so that results do not depend on installed fonts.</summary>
public sealed class SkiaTranslatedTextRenderer : ITranslatedTextRenderer, IDisposable
{
    private const string FontResource = "Pangolin-Regular.ttf";
    private const float MeasuringSize = 100;

    /// <summary>Thickens the light strokes of the font to match printed comic lettering.</summary>
    private const float StrokeToFontSize = 0.02f;

    private readonly SKTypeface _typeface;
    private readonly SKShaper _shaper;
    private readonly SKFont _measuringFont;
    private readonly Lock _shaperLock = new();

    public SkiaTranslatedTextRenderer()
    {
        using var stream = typeof(SkiaTranslatedTextRenderer).Assembly.GetManifestResourceStream(FontResource)
            ?? throw new InvalidOperationException($"The font {FontResource} is not embedded.");
        _typeface = SKTypeface.FromStream(stream);
        _shaper = new SKShaper(_typeface);
        _measuringFont = CreateFont(MeasuringSize);
        CapitalHeight = _measuringFont.Metrics.CapHeight / MeasuringSize;
    }

    public double CapitalHeight { get; }

    public double WidthOf(string text)
    {
        lock (_shaperLock)
        {
            return (_shaper.Shape(ToDrawnText(text), _measuringFont).Width / MeasuringSize) + StrokeToFontSize;
        }
    }

    public bool HasAllCharacters(string text) => _typeface.ContainsGlyphs(ToDrawnText(text));

    public PageImage Draw(PageImage page, IReadOnlyList<(FittedText Text, PixelColor Color)> texts)
    {
        using var bitmap = page.ToBitmap();
        using (var canvas = new SKCanvas(bitmap))
        {
            foreach (var (text, color) in texts)
            {
                DrawText(canvas, text, color);
            }
        }

        return bitmap.ToPageImage();
    }

    public void Dispose()
    {
        _measuringFont.Dispose();
        _shaper.Dispose();
        _typeface.Dispose();
    }

    private void DrawText(SKCanvas canvas, FittedText text, PixelColor color)
    {
        using var font = CreateFont((float)text.FontSize);
        using var fill = new SKPaint
        {
            Color = new SKColor(color.Red, color.Green, color.Blue),
            IsAntialias = true,
        };

        // Drawn separately: in one step, overlapping shapes inside a letter would cancel each other out.
        using var stroke = fill.Clone();
        stroke.Style = SKPaintStyle.Stroke;
        stroke.StrokeWidth = (float)text.FontSize * StrokeToFontSize;
        stroke.StrokeJoin = SKStrokeJoin.Round;
        foreach (var line in text.Lines)
        {
            var drawnText = ToDrawnText(line.Text);
            var left = line.CenterX - (WidthOf(line.Text) * text.FontSize / 2);
            lock (_shaperLock)
            {
                canvas.DrawShapedText(_shaper, drawnText, (float)left, (float)line.Baseline, font, fill);
                canvas.DrawShapedText(_shaper, drawnText, (float)left, (float)line.Baseline, font, stroke);
            }
        }
    }

    /// <summary>The font leaves a gap as wide as a letter around the Uzbek ʻ. The quotation mark ‘ looks the same without it.</summary>
    private static string ToDrawnText(string text) => text.Replace('ʻ', '‘');

    // Without hinting and with subpixel positions, widths grow evenly with the size.
    private SKFont CreateFont(float size) => new(_typeface, size)
    {
        Hinting = SKFontHinting.None,
        Subpixel = true,
        LinearMetrics = true,
    };
}
